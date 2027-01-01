using System.Linq;
using Content.Server.Chat.Managers;
using Content.Server.Shuttles.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Station.Components;
using Content.Shared.Xenoarchaeology.Artifact;
using Content.Shared.Xenoarchaeology.Artifact.Components;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.CentCom;

/// <summary>The operator can ask for assistance. Only an administrator can release the ghost roles.</summary>
public sealed partial class ResponseSystem : EntitySystem
{
    [Dependency] private IChatManager _admins = default!;
    [Dependency] private EmergencyShuttleSystem _emergency = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private WorkstationCentComConsoleSystem _consoles = default!;

    private sealed record Request(EntityUid Grid, TimeSpan Created)
    {
        public bool Dispatched;
    }

    private readonly Dictionary<EntityUid, Request> _requests = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StationGoalChangedEvent>(OnGoal);
        SubscribeLocalEvent<XenoArtifactComponent, ArtifactUnlockingFinishedEvent>(OnUnlocked);
        SubscribeLocalEvent<ResponseIntakeComponent, ActivateInWorldEvent>(OnIntake);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Clear());
        SubscribeLocalEvent<GameRunLevelChangedEvent>(ev =>
        {
            if (ev.New != GameRunLevel.InRound)
                Clear();
        });
        SubscribeLocalEvent<StationDataComponent, EntityTerminatingEvent>(OnDeleted);
    }

    private void OnDeleted(Entity<StationDataComponent> station, ref EntityTerminatingEvent args)
    {
        _requests.Remove(station.Owner);
        _missions.Remove(station.Owner);
    }

    private void Clear()
    {
        _requests.Clear();
        _missions.Clear();
    }

    public bool TryRequest(EntityUid console, EntityUid actor, EntityUid station, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 256 || reason.Any(char.IsControl)
            || _emergency.GetCentcommGrid(station) is not { } grid
            || !TryComp(console, out WorkstationCentComConsoleComponent? device) || !device.Operator
            || !_consoles.CanUse(console, actor, station)
            || Transform(console).GridUid != grid
            || _requests.TryGetValue(station, out var previous)
                && _timing.CurTime - previous.Created < TimeSpan.FromMinutes(2))
            return false;

        _requests[station] = new Request(grid, _timing.CurTime);
        _admins.SendAdminAnnouncement(Loc.GetString("ws-response-request",
            ("station", FormattedMessage.EscapeText(Name(station))),
            ("actor", FormattedMessage.EscapeText(Name(actor))),
            ("reason", FormattedMessage.EscapeText(reason.Trim())),
            ("id", GetNetEntity(station).ToString())));
        return true;
    }

    internal int Dispatch(EntityUid station, bool cburn)
    {
        if (!_requests.TryGetValue(station, out var request) || request.Dispatched
            || _timing.CurTime - request.Created > TimeSpan.FromMinutes(10)
            || _emergency.GetCentcommGrid(station) != request.Grid)
            return 0;

        var markers = new HashSet<Entity<ResponseMarkerComponent>>();
        _lookup.GetChildEntities(request.Grid, markers);
        var count = 0;
        foreach (var (uid, marker) in markers)
        {
            if (marker.Used || marker.Cburn != cburn || Transform(uid).GridUid != request.Grid)
                continue;

            marker.Used = true;
            SpawnAttachedTo(marker.Spawner, Transform(uid).Coordinates);
            count++;
        }

        request.Dispatched = count > 0;
        return count;
    }
}
