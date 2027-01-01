using System.Globalization;
using System.Linq;
using Content.Server.Access.Systems;
using Content.Shared.Inventory;

namespace Content.Server.Workstation.StationGoals;

public enum StationGoalEntryKind : byte
{
    Issued,
    Reprinted,
    Printed,
    Report,
    Reply,
    Cancelled,
    Form,
    IncomingFax,
}

/// <summary>
/// Server-only correspondence. OrderId identifies an issuance even if the same prototype
/// is assigned again. ReportId links a reply, print or reprint to the original document.
/// </summary>
public sealed record StationGoalEntry(
    int Id,
    int OrderId,
    string GoalId,
    StationGoalEntryKind Kind,
    TimeSpan Time,
    string Text,
    string Signature,
    int? ReportId,
    string[] Pages);

public sealed record StationGoalChangedEvent(EntityUid Station, string? GoalId);
public sealed record StationGoalPrintedEvent(EntityUid Station, int? DocumentId);

public sealed partial class StationGoalSystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private IdCardSystem _cards = default!;

    public const int MaxReportLength = 512;
    private const int HistoryLimit = 128;
    private readonly Dictionary<EntityUid, List<StationGoalEntry>> _history = new();
    // Keep IDs unique across stations and restarts, including stale UI requests.
    private int _nextEntryId;

    public int GetCurrentOrderId(EntityUid station) =>
        _orders.GetValueOrDefault(station)?.IssuedEntry?.Id ?? 0;

    public IReadOnlyList<string> GetIssuedPages(EntityUid station) =>
        _orders.GetValueOrDefault(station)?.IssuedEntry?.Pages ?? Array.Empty<string>();

    public IReadOnlyList<StationGoalEntry> GetHistory(EntityUid station) =>
        _history.TryGetValue(station, out var entries) ? entries : Array.Empty<StationGoalEntry>();

    /// <summary>Do not take the author's name from an editable ID card or a client message.</summary>
    public string GetSignature(EntityUid author)
    {
        var name = Name(author);
        if (_inventory.TryGetSlotEntity(author, "id", out var item) &&
            _cards.TryGetIdCard(item.Value, out var card) &&
            card.Comp.FullName == name &&
            !string.IsNullOrWhiteSpace(card.Comp.LocalizedJobTitle))
            return $"{name} ({card.Comp.LocalizedJobTitle})";

        return name;
    }

    /// <summary>
    /// The caller checks console access and resolves the station server-side.
    /// Keep a signed report even if no operator or powered command fax exists.
    /// </summary>
    public bool TrySubmitReport(EntityUid station, EntityUid author, string text, int? orderId = null)
    {
        if (!ValidMessage(text) || !CanWrite(station, author, orderId))
            return false;

        var signature = GetSignature(author);
        text = text.Trim();
        if (GetHistory(station).Any(e => e.Kind == StationGoalEntryKind.Report &&
                e.OrderId == GetCurrentOrderId(station) && e.Signature == signature && e.Text == text))
            return false;

        return SendDocument(station, author, StationGoalEntryKind.Report, text, signature);
    }

    public bool TryRequestForm(EntityUid station, EntityUid author, int? orderId = null)
    {
        return CanWrite(station, author, orderId) &&
            SendDocument(station, author, StationGoalEntryKind.Form, string.Empty, GetSignature(author));
    }

    public bool TryReply(EntityUid station, EntityUid author, int reportId, string text)
    {
        if (!ValidMessage(text) || !CanWrite(station, author))
            return false;

        var history = GetHistory(station);
        if (!history.Any(e => e.Id == reportId && e.Kind == StationGoalEntryKind.Report &&
                e.OrderId == GetCurrentOrderId(station)) ||
            history.Any(e => e.Kind == StationGoalEntryKind.Reply && e.ReportId == reportId))
            return false;

        return SendDocument(station, author, StationGoalEntryKind.Reply, text.Trim(), GetSignature(author), reportId);
    }

    public bool TryReprintDocument(EntityUid station, EntityUid author, int documentId)
    {
        if (!CanWrite(station, author))
            return false;

        var entry = GetHistory(station).FirstOrDefault(e => e.Id == documentId &&
            e.OrderId == GetCurrentOrderId(station) &&
            e.Kind is StationGoalEntryKind.Form or StationGoalEntryKind.Report or StationGoalEntryKind.Reply);
        if (entry == null || !TryStartCooldown(station, author, StationGoalEntryKind.Reprinted))
            return false;

        _fax.DeliverDocument(station, entry, reprint: true);
        Record(station, StationGoalEntryKind.Reprinted, signature: GetSignature(author), reportId: documentId);
        return true;
    }

    private bool CanWrite(EntityUid station, EntityUid author, int? orderId = null)
    {
        var current = GetCurrentOrderId(station);
        return current != 0 && (orderId == null || current == orderId) &&
            IsEligibleStation(station) && !TerminatingOrDeleted(author) && !string.IsNullOrWhiteSpace(Name(author));
    }

    private static bool ValidMessage(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxReportLength)
            return false;

        // The UI accepts plain text. Reject hidden directional overrides and control characters.
        return !text.Any(c => char.GetUnicodeCategory(c) == UnicodeCategory.Format ||
            char.IsControl(c) && c is not ('\r' or '\n'));
    }

    private bool TryStartCooldown(EntityUid station, EntityUid author, StationGoalEntryKind action)
    {
        var cooldowns = _orders[station].Cooldowns;
        if (cooldowns.TryGetValue((author, action), out var ready) && ready > _timing.CurTime)
            return false;

        cooldowns[(author, action)] = _timing.CurTime + TimeSpan.FromSeconds(5);
        return true;
    }

    private bool SendDocument(EntityUid station, EntityUid author, StationGoalEntryKind kind,
        string text, string signature, int? reportId = null)
    {
        if (!TryStartCooldown(station, author, kind))
            return false;

        var entry = Record(station, kind, text, signature, reportId);
        _fax.DeliverDocument(station, entry);
        return true;
    }

    private StationGoalEntry Record(EntityUid station, StationGoalEntryKind kind, string text = "",
        string signature = "", int? reportId = null, string[]? pages = null)
    {
        if (!_history.TryGetValue(station, out var history))
            _history.Add(station, history = new List<StationGoalEntry>());

        var id = ++_nextEntryId;
        var orderId = kind == StationGoalEntryKind.Issued ? id : GetCurrentOrderId(station);
        var goal = orderId == 0 ? string.Empty : _orders[station].Goal.ID;
        var entry = new StationGoalEntry(id, orderId, goal, kind, _timing.CurTime,
            text, signature, reportId, pages ?? Array.Empty<string>());
        history.Add(entry);
        if (history.Count > HistoryLimit)
        {
            // Reprints, receipts and ordinary fax traffic must not evict an active order
            // or cancel delivery of the report they refer to.
            var index = history.FindIndex(e => e.OrderId != orderId);
            if (index < 0)
                index = history.FindIndex(e => e.Kind is StationGoalEntryKind.Printed
                    or StationGoalEntryKind.Reprinted or StationGoalEntryKind.IncomingFax);
            if (index < 0)
                index = history.FindIndex(e => e.Id != orderId);

            var removed = history[index];
            history.RemoveAt(index);
            _fax.ClearDocument(station, removed.Id);
        }

        return entry;
    }

    private void OnGoalPrinted(StationGoalPrintedEvent args)
    {
        if (GetCurrentOrderId(args.Station) == 0)
            return;

        // A null document identifies the bridge original, the order ID its CentCom copy.
        Record(args.Station, StationGoalEntryKind.Printed, reportId: args.DocumentId);
    }

    private void OnIncomingFax(StationGoalIncomingFaxEvent args)
    {
        if (IsEligibleStation(args.Station) && !string.IsNullOrWhiteSpace(args.Text))
            Record(args.Station, StationGoalEntryKind.IncomingFax, args.Text, args.Signature);
    }

    private void CancelOrder(EntityUid station)
    {
        if (GetCurrentOrderId(station) != 0)
            Record(station, StationGoalEntryKind.Cancelled);

        _orders.Remove(station);
        _fax.Clear(station);
        _fax.ClearDocuments(station);
    }

    private void ClearRound()
    {
        _warnAt = _sendAt = null;
        foreach (var station in _orders.Keys)
        {
            _fax.Clear(station);
            _fax.ClearDocuments(station);
        }

        _orders.Clear();
        _history.Clear();
    }
}
