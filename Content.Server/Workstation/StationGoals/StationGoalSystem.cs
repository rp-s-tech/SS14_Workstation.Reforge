using System.Linq;
using Content.Server.Chat.Managers;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Station.Components;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.StationGoals;

/// <summary>Schedules independent orders on crewed stations. No CentComm map or operator is required.</summary>
public sealed partial class StationGoalSystem : EntitySystem
{
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private ServerStationJobsSystem _jobs = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private StationGoalFaxSystem _fax = default!;

    private readonly Dictionary<EntityUid, string> _maps = new();
    private readonly Dictionary<EntityUid, Order> _orders = new();
    private TimeSpan? _warnAt;
    private TimeSpan? _sendAt;

    private sealed class Order(StationGoalPrototype goal)
    {
        public readonly StationGoalPrototype Goal = goal;
        // Keep the actual issued pages for reprints, even if the station is renamed.
        public StationGoalEntry? IssuedEntry;
        public readonly Dictionary<(EntityUid Author, StationGoalEntryKind Action), TimeSpan> Cooldowns = new();
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PostGameMapLoad>(OnMapLoaded, after: [typeof(ServerStationSystem)]);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);
        SubscribeLocalEvent<StationDataComponent, ComponentRemove>(OnStationDeleted);
        SubscribeLocalEvent<StationGoalPrintedEvent>(OnGoalPrinted);
        SubscribeLocalEvent<StationGoalIncomingFaxEvent>(OnIncomingFax);
    }

    private void OnMapLoaded(PostGameMapLoad args)
    {
        foreach (var grid in args.Grids)
        {
            if (_stations.GetOwningStation(grid) is { } station)
                _maps[station] = args.GameMap.ID;
        }
    }

    private void OnStationDeleted(Entity<StationDataComponent> station, ref ComponentRemove args)
    {
        _fax.Clear(station.Owner);
        _fax.ClearDocuments(station.Owner);
        _history.Remove(station.Owner);
        _maps.Remove(station.Owner);
        _orders.Remove(station.Owner);
    }

    private void OnRestart(RoundRestartCleanupEvent args)
    {
        _maps.Clear();
        ClearRound();
    }

    public bool IsEligibleStation(EntityUid station)
    {
        return !TerminatingOrDeleted(station)
            && HasComp<StationDataComponent>(station)
            && HasComp<StationJobsComponent>(station)
            // Toggling emergency shuttles off removes StationCentcomm at runtime.
            && (HasComp<StationEventEligibleComponent>(station) || HasComp<StationCentcommComponent>(station));
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent args)
    {
        if (args.New == args.Old)
            return;

        if (args.New != GameRunLevel.InRound)
        {
            ClearRound();
            return;
        }

        // Use the active preset after fallback and spawning. Secret stays one preset
        // so the presence of an order cannot reveal the hidden rules.
        var presetId = _ticker.CurrentPreset?.ID;
        var query = EntityQueryEnumerator<StationJobsComponent, StationDataComponent>();
        while (query.MoveNext(out var station, out var jobs, out _))
        {
            var crew = _players.Sessions.Count(player => _jobs.TryGetPlayerJobs(station, player.UserId, out _, jobs));
            TryScheduleAutomaticGoal(station, _maps.GetValueOrDefault(station), crew, presetId);
        }
    }

    internal bool TryScheduleAutomaticGoal(EntityUid station, string? mapId, int crew, string? presetId)
    {
        return _config.GetCVar(StationGoalCVars.Enabled)
            && StationGoalModePolicy.Allows(presetId, crew,
                _config.GetCVar(StationGoalCVars.AllowedPresets),
                _config.GetCVar(StationGoalCVars.MinPlayers),
                _config.GetCVar(StationGoalCVars.MaxPlayers))
            && TryScheduleGoal(station, mapId, crew);
    }

    internal bool TryScheduleGoal(EntityUid station, string? mapId, int crew)
    {
        if (crew <= 0 || !IsEligibleStation(station) || _orders.ContainsKey(station))
            return false;

        var pool = ProtoMan.EnumeratePrototypes<StationGoalPrototype>()
            .Where(goal => goal.CanSelect(mapId, crew)).ToList();
        if (pool.Count == 0)
            return false;

        _orders.Add(station, new Order(_random.Pick(pool)));
        _warnAt ??= _timing.CurTime + TimeSpan.FromMinutes(1);
        _sendAt ??= _timing.CurTime + TimeSpan.FromMinutes(3);
        return true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        UpdateScheduledGoals(_timing.CurTime);
    }

    internal void UpdateScheduledGoals(TimeSpan now)
    {
        if (_sendAt is not { } sendAt)
            return;

        var send = now >= sendAt;
        if (!send && (_warnAt == null || now < _warnAt))
            return;

        _warnAt = null;
        if (send)
            _sendAt = null;

        foreach (var (station, order) in _orders)
        {
            if (order.IssuedEntry != null || !IsEligibleStation(station))
                continue;

            if (send)
                Issue(station, order);
            else
                Announce(station, "ws-station-goal-warning");
        }
    }

    /// <summary>Manual orders bypass the automatic crew and map filters.</summary>
    public bool SendGoal(EntityUid station, string goalId)
    {
        if (!IsEligibleStation(station)
            || !ProtoMan.TryIndex(goalId, out StationGoalPrototype? goal)
            || goal.Pages.Count == 0)
            return false;

        if (_orders.TryGetValue(station, out var current)
            && current.Goal.ID == goalId && current.IssuedEntry != null)
            return true;

        CancelOrder(station);
        var order = new Order(goal);
        _orders[station] = order;
        Issue(station, order);
        return true;
    }

    public bool DisableGoal(EntityUid station)
    {
        if (!IsEligibleStation(station))
            return false;

        CancelOrder(station);
        RaiseLocalEvent(new StationGoalChangedEvent(station, null));
        return true;
    }

    public bool ReprintGoal(EntityUid station)
    {
        if (!IsEligibleStation(station) || !_orders.TryGetValue(station, out var order)
            || order.IssuedEntry is not { } entry)
            return false;

        _fax.Deliver(station, entry.Pages, reprint: true);
        _fax.DeliverDocument(station, entry, reprint: true);
        Record(station, StationGoalEntryKind.Reprinted, reportId: entry.Id);
        return true;
    }

    public bool TryGetGoal(EntityUid station, out string? id, out FaxDeliveryStatus status, out bool sent)
    {
        if (!_orders.TryGetValue(station, out var order))
        {
            id = null;
            status = default;
            sent = false;
            return false;
        }

        id = order.Goal.ID;
        status = _fax.GetStatus(station);
        sent = order.IssuedEntry != null;
        return true;
    }

    private void Issue(EntityUid station, Order order)
    {
        var name = Name(station);
        var pages = order.Goal.Pages.Select(key => Loc.GetString(key, ("station", name))).ToArray();
        order.IssuedEntry = Record(station, StationGoalEntryKind.Issued,
            Loc.GetString(order.Goal.Announcement, ("station", name)),
            Loc.GetString("ws-station-goal-sender"), pages: pages);
        Announce(station, order.Goal.Announcement);
        PublishGoalNews(station, order.Goal);
        if (_fax.Deliver(station, pages) == 0)
        {
            _chatManager.SendAdminAnnouncement(Loc.GetString("ws-station-goal-no-fax",
                ("station", name), ("goal", order.Goal.ID)));
        }

        _fax.DeliverDocument(station, order.IssuedEntry);
        RaiseLocalEvent(new StationGoalChangedEvent(station, order.Goal.ID));
    }

    private void Announce(EntityUid station, string message)
    {
        _chat.DispatchStationAnnouncement(station,
            Loc.GetString(message, ("station", Name(station))),
            Loc.GetString("ws-station-goal-sender"));
    }
}
