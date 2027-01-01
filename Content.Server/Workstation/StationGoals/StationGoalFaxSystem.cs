using System.Linq;
using Content.Server.Fax;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared.Emag.Systems;
using Content.Shared.Fax.Components;
using Content.Shared.GameTicking;
using Content.Shared.Paper;
using Content.Shared.Station.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.StationGoals;

/// <summary>Optional opt-in for additional command faxes, including map overrides.</summary>
[RegisterComponent]
public sealed partial class StationGoalReceiverComponent : Component;

/// <summary>Page counts for the current order, plus the number of eligible machines.</summary>
public readonly record struct FaxDeliveryStatus(int Queued, int Printed, int Missing, int Recipients);

/// <summary>Ordinary device mail. Never treated as an authenticated command report.</summary>
public sealed record StationGoalIncomingFaxEvent(EntityUid Station, string Text, string Signature);

public sealed partial class StationGoalFaxSystem : EntitySystem
{
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private EmergencyShuttleSystem _shuttles = default!;
    [Dependency] private FaxSystem _fax = default!;
    [Dependency] private EmagSystem _emag = default!;

    private static readonly EntProtoId CaptainFax = "FaxMachineCaptain";
    private static readonly EntProtoId CentComFax = "FaxMachineCentcom";
    // The original order has a null key. Its CC copy and the subsequent correspondence
    // must not change the bridge delivery counters, even on a shared CC grid.
    private readonly Dictionary<(EntityUid Station, int? Document), Delivery> _deliveries = new();

    private sealed class Delivery(IReadOnlyList<string> pages, StationGoalEntryKind? kind = null, string? sender = null)
    {
        public readonly IReadOnlyList<string> Pages = pages;
        public readonly StationGoalEntryKind? Kind = kind;
        public readonly string? Sender = sender;
        public bool ToCentCom => Kind is StationGoalEntryKind.Issued or StationGoalEntryKind.Reprinted or StationGoalEntryKind.Report;
        public bool Confirmed;
        public readonly Dictionary<EntityUid, List<Page>> Copies = new();
    }

    private sealed class Page(FaxPrintout job)
    {
        public readonly FaxPrintout Job = job;
        public bool Printed;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FaxMachineComponent, FaxPrintAttemptEvent>(OnPrintAttempt);
        SubscribeLocalEvent<FaxMachineComponent, FaxPrintedEvent>(OnPrinted);
        SubscribeLocalEvent<FaxMachineComponent, FaxReceivedEvent>(OnIncoming);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);
    }

    // Neither the editable fax name nor its nuclear code / admin notification flags are an address.
    private bool IsRecipient(EntityUid uid, EntityUid station, bool toCentCom)
    {
        if (TerminatingOrDeleted(uid) || EntityManager.IsQueuedForDeletion(uid) || _emag.CheckFlag(uid, EmagType.Interaction))
            return false;

        var proto = MetaData(uid).EntityPrototype?.ID;
        if (toCentCom)
            return proto == CentComFax.Id && _shuttles.GetCentcommGrid(station) is { } grid && Transform(uid).GridUid == grid;

        return proto != CentComFax.Id && proto != "FaxMachineSyndie"
            && (proto == CaptainFax.Id || HasComp<StationGoalReceiverComponent>(uid))
            && _stations.GetOwningStation(uid) == station;
    }

    private void OnIncoming(Entity<FaxMachineComponent> ent, ref FaxReceivedEvent args)
    {
        // Only a directed packet accepted by the actual CC machine counts. Local copies,
        // generated orders and arbitrary fax labels do not establish station ownership.
        var sender = args.Sender;
        if (!TryComp<FaxMachineComponent>(sender, out var source)
            || MetaData(sender).EntityPrototype?.ID == "FaxMachineSyndie" || _emag.CheckFlag(sender, EmagType.Interaction)
            || _stations.GetOwningStation(sender) is not { } station || !IsRecipient(ent.Owner, station, true)
            || !ent.Comp.PrintingQueue.Contains(args.Job))
            return;

        var text = FormattedMessage.RemoveMarkupPermissive(args.Job.Content);
        const int limit = StationGoalSystem.MaxReportLength;
        if (text.Length > limit)
            text = text[..(char.IsHighSurrogate(text[limit - 2]) ? limit - 2 : limit - 1)] + "…";

        RaiseLocalEvent(new StationGoalIncomingFaxEvent(station, text, _fax.GetFaxName(source)));
    }

    /// <summary>
    /// Accept an order once per device. A retry can reach a replacement device.
    /// Explicit reprints never duplicate a batch that is still in the queue, even during a power cut.
    /// The caller must clear the previous order before issuing a different one.
    /// </summary>
    public int Deliver(EntityUid station, IReadOnlyList<string> pages, bool reprint = false)
    {
        if (pages.Count == 0 || !HasComp<StationDataComponent>(station))
            return 0;

        if (!_deliveries.TryGetValue((station, null), out var delivery))
            _deliveries.Add((station, null), delivery = new Delivery(pages));

        return Dispatch(station, delivery, reprint);
    }

    /// <summary>Freeze the document on first dispatch, including when its destination is unavailable.</summary>
    public FaxDeliveryStatus DeliverDocument(EntityUid station, StationGoalEntry entry, bool reprint = false)
    {
        if (!HasComp<StationDataComponent>(station))
            return default;

        if (!_deliveries.TryGetValue((station, entry.Id), out var delivery))
        {
            var name = Name(station);
            var address = ("station", FormattedMessage.EscapeText(name));
            var order = ("order", entry.OrderId);
            var body = ("body", FormattedMessage.EscapeText(entry.Text));
            var signature = ("signature", FormattedMessage.EscapeText(entry.Signature));
            IReadOnlyList<string> pages = entry.Kind switch
            {
                StationGoalEntryKind.Issued or StationGoalEntryKind.Reprinted => entry.Pages,
                StationGoalEntryKind.Form => [Loc.GetString("ws-goal-fax-form", address, order)],
                StationGoalEntryKind.Report => [Loc.GetString("ws-goal-fax-report", address, order,
                    ("report", entry.Id), body, signature)],
                StationGoalEntryKind.Reply when entry.ReportId is { } report =>
                    [Loc.GetString("ws-goal-fax-reply", address, order, ("report", report), body, signature)],
                _ => [],
            };
            if (pages.Count == 0)
                return default;

            delivery = new Delivery(pages, entry.Kind, entry.Kind == StationGoalEntryKind.Report ? name : null);
            _deliveries.Add((station, entry.Id), delivery);
        }

        Dispatch(station, delivery, reprint);
        return GetDocumentStatus(station, entry.Id);
    }

    private FaxPrintout CreatePrintout(Delivery delivery, string content, string prototypeId, string? label)
    {
        var title = delivery.Kind switch
        {
            StationGoalEntryKind.Issued or StationGoalEntryKind.Reprinted => Loc.GetString("ws-goal-fax-copy-title"),
            StationGoalEntryKind.Form => Loc.GetString("ws-goal-fax-form-title"),
            StationGoalEntryKind.Report => Loc.GetString("ws-goal-fax-report-title"),
            StationGoalEntryKind.Reply => Loc.GetString("ws-goal-fax-reply-title"),
            _ => Loc.GetString("ws-station-goal-paper"),
        };
        var sender = delivery.Sender ?? Loc.GetString("ws-station-goal-sender");
        // The editable blank is deliberately unsigned. Only sealed documents carry official stamps.
        if (delivery.Kind == StationGoalEntryKind.Form)
            return new FaxPrintout(content, title, label, prototypeId, senderFaxName: sender);

        var report = delivery.Kind == StationGoalEntryKind.Report;
        return new FaxPrintout(content, title, label, prototypeId,
            report ? "paper_stamp-cap" : "paper_stamp-centcom",
            [new StampDisplayInfo
            {
                StampedName = report ? "stamp-component-stamped-name-captain" : "stamp-component-stamped-name-centcom",
                StampedColor = Color.FromHex(report ? "#3681bb" : "#006600"),
            }],
            locked: true,
            senderFaxName: sender);
    }

    private int Dispatch(EntityUid station, Delivery delivery, bool reprint)
    {
        var pages = delivery.Pages;
        // A moved machine cannot regain its pending copies when it later returns.
        foreach (var old in delivery.Copies.Keys.ToArray())
        {
            if (HasComp<FaxMachineComponent>(old) && IsRecipient(old, station, delivery.ToCentCom))
                continue;

            CancelPending(old, delivery.Copies[old]);
            delivery.Copies.Remove(old);
        }

        var recipients = 0;
        var query = EntityQueryEnumerator<FaxMachineComponent>();
        while (query.MoveNext(out var uid, out var fax))
        {
            if (!IsRecipient(uid, station, delivery.ToCentCom))
                continue;

            recipients++;
            if (delivery.Copies.TryGetValue(uid, out var existing)
                && (existing.Any(page => fax.PrintingQueue.Contains(page.Job))
                    || !reprint && existing.All(page => page.Printed)))
                continue;

            var copy = new List<Page>(pages.Count);
            delivery.Copies[uid] = copy;
            if (reprint)
                delivery.Confirmed = false;
            for (var index = 0; index < pages.Count; index++)
            {
                // A failed job after a partial print must not cause an automatic retry of previous sheets.
                if (!reprint && existing != null && index < existing.Count && existing[index].Printed)
                {
                    copy.Add(existing[index]);
                    continue;
                }

                var label = pages.Count > 1
                    ? Loc.GetString("ws-station-goal-page", ("page", index + 1), ("total", pages.Count))
                    : null;
                var job = CreatePrintout(delivery, pages[index], fax.PrintPaperId.Id, label);
                copy.Add(new Page(job));
                _fax.Receive(uid, job, component: fax,
                    notifyAdmins: delivery.Kind is not (StationGoalEntryKind.Issued or StationGoalEntryKind.Reprinted));
            }
        }

        return recipients;
    }

    public FaxDeliveryStatus GetStatus(EntityUid station) => Status(station, null);

    public FaxDeliveryStatus GetDocumentStatus(EntityUid station, int id) => Status(station, id);

    private FaxDeliveryStatus Status(EntityUid station, int? id)
    {
        if (!_deliveries.TryGetValue((station, id), out var delivery))
            return default;

        var queued = 0;
        var printed = 0;
        var missing = delivery.Copies.Count == 0 ? delivery.Pages.Count : 0;
        var recipients = 0;
        var query = EntityQueryEnumerator<FaxMachineComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (IsRecipient(uid, station, delivery.ToCentCom))
                recipients++;
        }

        foreach (var (uid, pages) in delivery.Copies)
        {
            var eligible = TryComp<FaxMachineComponent>(uid, out var fax) && IsRecipient(uid, station, delivery.ToCentCom);
            foreach (var page in pages)
            {
                if (page.Printed)
                    printed++;
                else if (eligible && fax!.PrintingQueue.Contains(page.Job))
                    queued++;
                else
                    missing++;
            }
        }

        return new FaxDeliveryStatus(queued, printed, missing, recipients);
    }

    private void OnPrintAttempt(Entity<FaxMachineComponent> ent, ref FaxPrintAttemptEvent args)
    {
        // A powered-down machine may have been moved to a different station before it came back online.
        var job = args.Job;
        foreach (var (key, delivery) in _deliveries)
        {
            if (!delivery.Copies.TryGetValue(ent.Owner, out var pages) || !pages.Any(page => page.Job == job))
                continue;

            if (!IsRecipient(ent.Owner, key.Station, delivery.ToCentCom))
                args.Cancelled = true;
            return;
        }
    }

    private void OnPrinted(Entity<FaxMachineComponent> ent, ref FaxPrintedEvent args)
    {
        if (!HasComp<PaperComponent>(args.Printed))
            return;

        var job = args.Job;
        foreach (var (key, delivery) in _deliveries)
        {
            if (!delivery.Copies.TryGetValue(ent.Owner, out var pages)
                || pages.Find(page => page.Job == job) is not { } printed)
                continue;

            printed.Printed = true;
            if (!delivery.Confirmed && pages.All(page => page.Printed))
            {
                delivery.Confirmed = true;
                RaiseLocalEvent(new StationGoalPrintedEvent(key.Station, key.Document));
            }
            return;
        }
    }

    public void Clear(EntityUid station) => RemoveDelivery(station, null);

    public void ClearDocument(EntityUid station, int id) => RemoveDelivery(station, id);

    public void ClearDocuments(EntityUid station)
    {
        foreach (var key in _deliveries.Keys.Where(key => key.Station == station && key.Document != null).ToArray())
            RemoveDelivery(station, key.Document);
    }

    private void RemoveDelivery(EntityUid station, int? id)
    {
        if (!_deliveries.Remove((station, id), out var delivery))
            return;

        foreach (var (uid, pages) in delivery.Copies)
            CancelPending(uid, pages);
    }

    private void CancelPending(EntityUid uid, List<Page> pages)
    {
        foreach (var page in pages)
        {
            if (!page.Printed)
                _fax.CancelPrint(uid, page.Job);
        }
    }

    private void OnRestart(RoundRestartCleanupEvent args)
    {
        foreach (var key in _deliveries.Keys.ToArray())
            RemoveDelivery(key.Station, key.Document);
    }
}
