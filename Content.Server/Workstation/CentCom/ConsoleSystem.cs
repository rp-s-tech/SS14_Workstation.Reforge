using System.Globalization;
using System.Linq;
using Content.Server.Access.Systems;
using Content.Server.Chat.Systems;
using Content.Server.Communications;
using Content.Server.Popups;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.ActionBlocker;
using Content.Shared.Chat;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Station.Components;
using Content.Shared.UserInterface;
using Content.Shared.Verbs;
using Content.Shared.Workstation.CentCom;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.CentCom;

[RegisterComponent]
public sealed partial class WorkstationCentComConsoleComponent : Component
{
    [DataField] public bool Operator;
    public readonly Dictionary<EntityUid, EntityUid> Selections = new();
}

/// <summary>Private station correspondence. Never share a user's selection or history via SetUiState.</summary>
public sealed partial class WorkstationCentComConsoleSystem : EntitySystem
{
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private PopupSystem _popups = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private IdCardSystem _cards = default!;
    [Dependency] private AccessReaderSystem _reader = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private OperatorSystem _operators = default!;
    [Dependency] private ResponseSystem _response = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private ServerStationJobsSystem _jobs = default!;
    [Dependency] private EmergencyShuttleSystem _emergency = default!;
    [Dependency] private StationGoalSystem _goals = default!;
    [Dependency] private StationGoalFaxSystem _fax = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const WorkstationCentComUiKey Key = WorkstationCentComUiKey.Key;
    private readonly Dictionary<(EntityUid, CentComAction), TimeSpan> _publicationCooldowns = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<CommunicationsConsoleComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs);
        SubscribeLocalEvent<WorkstationCentComConsoleComponent, ActivatableUIOpenAttemptEvent>(OnOpenAttempt);
        SubscribeLocalEvent<WorkstationCentComConsoleComponent, WorkstationCentComMessage>(OnMessage);
        SubscribeLocalEvent<WorkstationCentComConsoleComponent, BoundUIClosedEvent>(OnClosed);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _publicationCooldowns.Clear());
    }

    // Install only on a live map. Uninitialized prototypes must survive editor saves unchanged.
    internal void InitializeBridge(Entity<CommunicationsConsoleComponent> ent)
    {
        // Leave the normal bridge UI intact and never install this on a global or hostile console.
        if (ent.Comp.Global || MetaData(ent).EntityPrototype?.ID != "ComputerComms")
            return;

        EnsureComp<WorkstationCentComConsoleComponent>(ent);
        _ui.SetUi(ent.Owner, Key, new InterfaceData("WorkstationCentComBoundUserInterface"));
    }

    private void OnVerbs(EntityUid uid, CommunicationsConsoleComponent component, GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || _stations.GetOwningStation(uid) is not { } station ||
            !CanUse(uid, args.User, station))
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("ws-cc-console-open"),
            Act = () =>
            {
                if (CanUse(uid, args.User, station))
                    _ui.TryOpenUi(uid, Key, args.User);
            },
        });
    }

    private void OnOpenAttempt(EntityUid uid, WorkstationCentComConsoleComponent component, ActivatableUIOpenAttemptEvent args)
    {
        // This event also fires for the original bridge console. Preserve its own activation rules.
        if (!component.Operator || args.Cancelled || _operators.IsOperator(args.User))
            return;

        args.Cancel();
        if (!args.Silent)
            _popups.PopupEntity(Loc.GetString("ws-cc-console-restricted"), uid, args.User);
    }

    private void OnClosed(EntityUid uid, WorkstationCentComConsoleComponent component, BoundUIClosedEvent args)
    {
        if (Equals(args.UiKey, Key))
            component.Selections.Remove(args.Actor);
    }

    private void OnMessage(EntityUid uid, WorkstationCentComConsoleComponent component, WorkstationCentComMessage msg)
    {
        if (!Equals(msg.UiKey, Key) || !_ui.IsUiOpen(uid, Key, msg.Actor))
            return;

        if (Handle(uid, msg.Actor, msg) is { } state)
            _ui.ServerSendUiMessage(uid, Key, state, msg.Actor);
        else
            _ui.CloseUi(uid, Key, msg.Actor);
    }

    public bool CanUse(EntityUid console, EntityUid actor, EntityUid station)
    {
        return TryComp(console, out WorkstationCentComConsoleComponent? device) &&
            HasAccess(console, actor, device) && CanReach(console, device, station);
    }

    private bool HasAccess(EntityUid console, EntityUid actor, WorkstationCentComConsoleComponent device)
    {
        if (TerminatingOrDeleted(console) || TerminatingOrDeleted(actor) ||
            !TryComp(console, out ApcPowerReceiverComponent? receiver) || !receiver.Powered ||
            !Transform(console).Anchored || Transform(console).GridUid is not { } grid ||
            Transform(actor).GridUid != grid || !_blocker.CanInteract(actor, console) ||
            !_interaction.InRangeUnobstructed(actor, console, range: 2f) ||
            !TryComp(console, out AccessReaderComponent? reader) || !_reader.IsAllowed(actor, console, reader))
            return false;

        if (device.Operator)
            return _operators.IsOperator(actor);

        // A held card can pass the regular computer reader. Require captain's access in the ID slot.
        if (!TryComp(console, out CommunicationsConsoleComponent? comms) || comms.Global ||
            !_inventory.TryGetSlotEntity(actor, "id", out var item) || !_cards.TryGetIdCard(item.Value, out var card))
            return false;

        var tags = _reader.FindAccessTags(actor, [card.Owner]);
        return tags.Contains("Captain") && tags.Contains("Command");
    }

    private bool CanReach(EntityUid console, WorkstationCentComConsoleComponent device, EntityUid station)
    {
        return _goals.IsEligibleStation(station) && (device.Operator
            ? Transform(console).GridUid is { } grid && grid == _emergency.GetCentcommGrid(station)
            : _stations.GetOwningStation(console) == station);
    }

    /// <summary>Resolves every address against current station routes. A stale selection never falls back to another station.</summary>
    public WorkstationCentComState? Handle(EntityUid console, EntityUid actor, WorkstationCentComMessage msg)
    {
        if (!TryComp(console, out WorkstationCentComConsoleComponent? device) || !HasAccess(console, actor, device))
            return null;

        var state = new WorkstationCentComState { IsOperator = device.Operator };
        EntityUid? selected = null;
        if (device.Operator)
        {
            device.Selections.TryGetValue(actor, out var previous);
            var query = EntityQueryEnumerator<StationDataComponent>();
            while (query.MoveNext(out var candidate, out _))
            {
                if (!CanReach(console, device, candidate))
                    continue;

                var id = GetNetEntity(candidate);
                state.Stations.Add(new CentComStationInfo(id, Name(candidate)));
                if (msg.Action == CentComAction.Select ? msg.Station == id : candidate == previous)
                    selected = candidate;
            }

            if (selected is not { } target)
            {
                device.Selections.Remove(actor);
                if (msg.Action != CentComAction.Refresh || state.Stations.Count == 0)
                    state.Status = Loc.GetString("ws-cc-console-no-route");
                return state;
            }
            device.Selections[actor] = target;
        }
        else
        {
            if (_stations.GetOwningStation(console) is not { } local || !CanReach(console, device, local))
                return null;

            selected = local;
            state.Stations.Add(new CentComStationInfo(GetNetEntity(local), Name(local)));
        }

        var station = selected.Value;
        state.Selected = GetNetEntity(station);
        state.OrderId = _goals.GetCurrentOrderId(station);
        if (msg.Action is not (CentComAction.Select or CentComAction.Refresh))
        {
            if (msg.Station != state.Selected || msg.OrderId != state.OrderId)
                state.Status = Loc.GetString("ws-cc-console-stale");
            else if (TryWrite(console, actor, station, device.Operator, msg))
            {
                state.Succeeded = msg.Action;
                state.Status = Loc.GetString("ws-cc-console-accepted");
            }
            else
                state.Status = Loc.GetString(msg.Action == CentComAction.RequestResponse
                    ? "ws-cc-console-response-rejected"
                    : "ws-cc-console-rejected");
        }

        state.CrewCount = _players.Sessions.Count(player => _jobs.TryGetPlayerJobs(station, player.UserId, out _));
        state.Goal = string.Join("\n\n", _goals.GetIssuedPages(station));
        AddHistory(station, state);
        return state;
    }

    private bool TryWrite(EntityUid console, EntityUid actor, EntityUid station, bool isOperator, WorkstationCentComMessage msg)
    {
        switch (msg.Action)
        {
            case CentComAction.Announce or CentComAction.News when isOperator:
                return Publish(station, actor, msg);
            case CentComAction.RequestResponse when isOperator:
                return ValidText(msg.Text, CentComLimits.Announcement) &&
                    _response.TryRequest(console, actor, station, msg.Text.Trim());
            case CentComAction.Form when !isOperator && msg.OrderId > 0:
                return _goals.TryRequestForm(station, actor, msg.OrderId);
            case CentComAction.Report when !isOperator && msg.OrderId > 0:
                return _goals.TrySubmitReport(station, actor, msg.Text, msg.OrderId);
            case CentComAction.Reply when isOperator && msg.OrderId > 0:
                return _goals.TryReply(station, actor, msg.ReportId, msg.Text);
            case CentComAction.Reprint when msg.OrderId > 0:
                return _goals.GetHistory(station).Any(e => e.Id == msg.ReportId &&
                    e.OrderId == msg.OrderId && CanReprint(e.Kind, isOperator)) &&
                    _goals.TryReprintDocument(station, actor, msg.ReportId);
            default:
                return false;
        }
    }

    private static bool CanReprint(StationGoalEntryKind kind, bool isOperator) => isOperator
        ? kind == StationGoalEntryKind.Reply
        : kind is StationGoalEntryKind.Report or StationGoalEntryKind.Form;

    private static bool ValidText(string text, int limit) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= limit &&
        !text.Any(c => char.GetUnicodeCategory(c) == UnicodeCategory.Format ||
            char.IsControl(c) && c is not ('\r' or '\n'));

    private bool Publish(EntityUid station, EntityUid actor, WorkstationCentComMessage msg)
    {
        var key = (station, msg.Action);
        var news = msg.Action == CentComAction.News;
        if (_publicationCooldowns.GetValueOrDefault(key) > _timing.CurTime ||
            !ValidText(msg.Text, news ? CentComLimits.News : CentComLimits.Announcement))
            return false;

        var author = _goals.GetSignature(actor);
        if (news)
        {
            if (!_goals.TryPublishNews(station, author, msg.Text.Trim()))
                return false;
        }
        else
        {
            var text = SharedChatSystem.SanitizeAnnouncement(msg.Text.Trim(), CentComLimits.Announcement);
            if (string.IsNullOrWhiteSpace(text))
                return false;

            _chat.DispatchStationAnnouncement(station, text, Loc.GetString("ws-station-goal-sender"), signature: author);
        }
        _publicationCooldowns[key] = _timing.CurTime + TimeSpan.FromSeconds(30);
        return true;
    }

    private void AddHistory(EntityUid station, WorkstationCentComState state)
    {
        var history = _goals.GetHistory(station);
        var answered = history.Where(e => e.Kind == StationGoalEntryKind.Reply)
            .Select(e => e.ReportId).ToHashSet();
        foreach (var entry in history)
        {
            if (entry.Kind == StationGoalEntryKind.IncomingFax && !state.IsOperator)
                continue;

            var title = Loc.GetString(entry.OrderId == 0 ? "ws-cc-console-history-unassigned" : "ws-cc-console-history",
                ("id", entry.Id), ("order", entry.OrderId), ("time", entry.Time.ToString(@"hh\:mm\:ss")),
                ("action", Loc.GetString($"ws-cc-console-event-{entry.Kind.ToString().ToLowerInvariant()}")));
            if (entry.ReportId is { } source)
                title += $" (№{source})";
            if (!string.IsNullOrWhiteSpace(entry.Signature))
                title += $" — {entry.Signature}";

            if (state.OrderId > 0 && entry.OrderId == state.OrderId)
            {
                if (state.IsOperator && entry.Kind == StationGoalEntryKind.Report && !answered.Contains(entry.Id))
                    state.ReportIds.Add(entry.Id);
                if (CanReprint(entry.Kind, state.IsOperator))
                    state.DocumentIds.Add(entry.Id);

                if (entry.Kind == StationGoalEntryKind.Issued)
                    title += DeliveryStatus(_fax.GetStatus(station)) + DeliveryStatus(_fax.GetDocumentStatus(station, entry.Id), true);
                else if (entry.Kind is StationGoalEntryKind.Form or StationGoalEntryKind.Report or StationGoalEntryKind.Reply)
                    title += DeliveryStatus(_fax.GetDocumentStatus(station, entry.Id));
            }
            if (state.IsOperator
                ? entry.Kind is StationGoalEntryKind.Report or StationGoalEntryKind.IncomingFax
                : entry.Kind == StationGoalEntryKind.Reply)
                state.InboxIndices.Add(state.History.Count);

            state.History.Add(string.IsNullOrWhiteSpace(entry.Text) ? title : title + "\n" + entry.Text);
        }
    }

    private string DeliveryStatus(FaxDeliveryStatus status, bool copy = false) =>
        "\n" + Loc.GetString(copy ? "ws-cc-console-copy" : "ws-cc-console-delivery",
            ("printed", status.Printed), ("queued", status.Queued), ("missing", status.Missing));
}
