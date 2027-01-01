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
        public string[]? IssuedPages;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PostGameMapLoad>(OnMapLoaded, after: [typeof(ServerStationSystem)]);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);
        SubscribeLocalEvent<StationDataComponent, ComponentRemove>(OnStationDeleted);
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
        _maps.Remove(station.Owner);
        _orders.Remove(station.Owner);
    }

    private void OnRestart(RoundRestartCleanupEvent args)
    {
        _maps.Clear();
        _orders.Clear();
        _warnAt = _sendAt = null;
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
            _warnAt = _sendAt = null;
            foreach (var station in _orders.Keys)
                _fax.Clear(station);
            _orders.Clear();
            return;
        }

        // RoundStartingEvent precedes the preset check and player spawning.
        if (!_config.GetCVar(StationGoalCVars.Enabled)
            || _ticker.CurrentPreset?.ID is "Sandbox" or "Deathmatch")
            return;

        var query = EntityQueryEnumerator<StationJobsComponent, StationDataComponent>();
        while (query.MoveNext(out var station, out var jobs, out _))
        {
            var crew = _players.Sessions.Count(player => _jobs.TryGetPlayerJobs(station, player.UserId, out _, jobs));
            TryScheduleGoal(station, _maps.GetValueOrDefault(station), crew);
        }
    }

    internal bool TryScheduleGoal(EntityUid station, string? mapId, int crew)
    {
        if (crew == 0 || !IsEligibleStation(station) || _orders.ContainsKey(station))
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
            if (order.IssuedPages != null || !IsEligibleStation(station))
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
            && current.Goal.ID == goalId && current.IssuedPages != null)
            return true;

        _fax.Clear(station);
        var order = new Order(goal);
        _orders[station] = order;
        Issue(station, order);
        return true;
    }

    public bool DisableGoal(EntityUid station)
    {
        if (!IsEligibleStation(station))
            return false;

        _orders.Remove(station);
        _fax.Clear(station);
        return true;
    }

    public bool ReprintGoal(EntityUid station)
    {
        if (!IsEligibleStation(station) || !_orders.TryGetValue(station, out var order)
            || order.IssuedPages == null)
            return false;

        _fax.Deliver(station, order.IssuedPages, reprint: true);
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
        sent = order.IssuedPages != null;
        return true;
    }

    private void Issue(EntityUid station, Order order)
    {
        var name = Name(station);
        order.IssuedPages = order.Goal.Pages.Select(key => Loc.GetString(key, ("station", name))).ToArray();
        Announce(station, order.Goal.Announcement);
        if (_fax.Deliver(station, order.IssuedPages) == 0)
        {
            _chatManager.SendAdminAnnouncement(Loc.GetString("ws-station-goal-no-fax",
                ("station", name), ("goal", order.Goal.ID)));
        }
    }

    private void Announce(EntityUid station, string message)
    {
        _chat.DispatchStationAnnouncement(station,
            Loc.GetString(message, ("station", Name(station))),
            Loc.GetString("ws-station-goal-sender"));
    }
}
