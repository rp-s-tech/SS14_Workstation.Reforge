using System.Linq;
using Content.Server.Cargo.Components;
using Content.Server.Chat.Systems;
using Content.Server.Maps;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Cargo.Components;
using Content.Shared.Shuttles.Components;
using Content.Shared.Xenoarchaeology.Artifact;
using Content.Shared.Xenoarchaeology.Artifact.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.CentCom;

public sealed partial class ResponseSystem
{
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private MapOverrideSystem _loader = default!;
    [Dependency] private MapSystem _maps = default!;
    [Dependency] private ShuttleSystem _shuttles = default!;
    [Dependency] private DockingSystem _docking = default!;
    [Dependency] private IRobustRandom _random = default!;

    private enum Phase : byte { Inbound, Unloading, FiveMinutes, LastCall, Research }

    private sealed class Mission(EntityUid destination, TimeSpan due)
    {
        public readonly EntityUid Destination = destination;
        public readonly HashSet<EntityUid> Pending = [];
        public readonly HashSet<EntityUid> Studied = [];
        public readonly HashSet<EntityUid> Reports = [];
        public EntityUid? Courier;
        public Phase Stage;
        public TimeSpan Due = due;
        public int Attempts;
    }

    private readonly Dictionary<EntityUid, Mission> _missions = new();

    private void OnGoal(StationGoalChangedEvent ev)
    {
        // Never delete a grid once it has been exposed to players or their belongings.
        _missions.Remove(ev.Station);
        if (ev.GoalId != "StationGoalMultiOne")
            return;

        if (_emergency.GetCentcommGrid(ev.Station) is not { } grid || !HasIntake(grid))
        {
            Announce(ev.Station, "ws-artifact-unavailable");
            return;
        }

        _missions.Add(ev.Station, new Mission(grid, _timing.CurTime + TimeSpan.FromMinutes(5)));
    }

    private bool HasIntake(EntityUid grid)
    {
        var terminals = new HashSet<Entity<ResponseIntakeComponent>>();
        _lookup.GetChildEntities(grid, terminals);
        return terminals.Count > 0;
    }

    private void Announce(EntityUid station, string key, int count = 0)
    {
        _chat.DispatchStationAnnouncement(station, Loc.GetString(key, ("count", count)),
            Loc.GetString("ws-station-goal-sender"));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_missions.Count != 0)
            Advance(_timing.CurTime);
    }

    internal void Advance(TimeSpan now)
    {
        foreach (var (station, mission) in _missions)
        {
            if (mission.Due > now)
                continue;

            if (_emergency.GetCentcommGrid(station) != mission.Destination
                || !HasIntake(mission.Destination)
                || mission.Pending.Any(uid => TerminatingOrDeleted(uid) || !HasComp<XenoArtifactComponent>(uid)))
            {
                _missions.Remove(station);
                Announce(station, "ws-artifact-lost");
                continue;
            }

            if (mission.Courier is { } courier && TerminatingOrDeleted(courier))
            {
                mission.Courier = null;
                mission.Stage = Phase.Research;
                Announce(station, "ws-artifact-courier-lost");
            }

            switch (mission.Stage)
            {
                case Phase.Inbound:
                    if (!Deliver(station, mission))
                    {
                        if (++mission.Attempts >= 4)
                        {
                            _missions.Remove(station);
                            Announce(station, "ws-artifact-unavailable");
                            break;
                        }

                        mission.Due = now + TimeSpan.FromMinutes(1);
                        Announce(station, "ws-artifact-busy");
                        break;
                    }

                    mission.Stage = Phase.Unloading;
                    mission.Due = now + TimeSpan.FromMinutes(5);
                    Announce(station, "ws-artifact-unload", mission.Pending.Count);
                    break;
                case Phase.Unloading:
                    mission.Stage = Phase.FiveMinutes;
                    mission.Due = now + TimeSpan.FromSeconds(270);
                    Announce(station, "ws-artifact-five");
                    break;
                case Phase.FiveMinutes:
                    mission.Stage = Phase.LastCall;
                    mission.Due = now + TimeSpan.FromSeconds(30);
                    Announce(station, "ws-artifact-thirty");
                    break;
                case Phase.LastCall:
                    var departed = Depart(station, mission);
                    mission.Stage = Phase.Research;
                    mission.Due = now + TimeSpan.FromSeconds(30);
                    Announce(station, departed ? "ws-artifact-research" : "ws-artifact-held");
                    break;
                case Phase.Research:
                    mission.Due = now + TimeSpan.FromSeconds(30);
                    break;
            }
        }
    }

    private bool Deliver(EntityUid station, Mission mission)
    {
        if (_stations.GetLargestGrid(station) is not { } target)
            return false;

        // Only a private staging map is disposable. A failed dock never sends cargo to a random location.
        _maps.CreateMap(out var staging);
        try
        {
            if (!_loader.TryLoadGrid(staging, new ResPath("/Maps/Shuttles/cargo.yml"), out var grid)
                || !HasComp<ShuttleComponent>(grid.Value.Owner))
                return false;

            var shuttle = grid.Value.Owner;
            // cargo.yml uses plain CargoPallet entities. Only the trade variants
            // have CargoPalletComponent, which is not required for unloading.
            var children = new HashSet<Entity<MetaDataComponent>>();
            _lookup.GetChildEntities(shuttle, children);
            var count = _random.Next(2, 5);
            var pallets = children.Where(e => e.Comp.EntityPrototype?.ID == "CargoPallet"
                    || HasComp<CargoPalletComponent>(e.Owner))
                .Where(e => Transform(e.Owner).ParentUid == shuttle && Transform(e.Owner).Anchored)
                .Take(count).ToArray();
            if (pallets.Length != count || !Dock(shuttle, target))
                return false;

            RemComp<CargoShuttleComponent>(shuttle);
            mission.Courier = shuttle;
            foreach (var pallet in pallets)
            {
                var artifact = SpawnAttachedTo(_random.Prob(0.5f) ? "ComplexXenoArtifact" : "ComplexXenoArtifactItem",
                    Transform(pallet.Owner).Coordinates);
                mission.Pending.Add(artifact);
            }

            return true;
        }
        finally
        {
            _maps.DeleteMap(staging);
        }
    }

    private bool Dock(EntityUid shuttle, EntityUid target)
    {
        var ports = _docking.GetDocks(shuttle);
        if (ports.Any(port => port.Comp.Docked))
            return false;

        foreach (var (uid, dock) in _docking.GetDocks(target))
        {
            if (dock.Docked || HasComp<PriorityDockComponent>(uid) || HasComp<GridFillComponent>(uid))
                continue;

            foreach (var (port, comp) in ports)
            {
                if (_docking.GetDockingConfig(shuttle, target, port, comp, uid, dock) is not { } config)
                    continue;

                _shuttles.FTLDock((shuttle, Transform(shuttle)), config);
                return true;
            }
        }

        return false;
    }

    private bool Depart(EntityUid station, Mission mission)
    {
        if (mission.Courier is not { } courier || !HasComp<ShuttleComponent>(courier)
            || HasComp<FTLComponent>(courier) || _stations.GetLargestGrid(station) is not { } target
            || mission.Pending.Any(uid => Transform(uid).GridUid == courier))
            return false;

        var actors = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (actors.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == courier)
                return false;
        }

        var ports = _docking.GetDocks(courier).Where(port => port.Comp.Docked).ToArray();
        if (ports.Length == 0 || ports.Any(port => port.Comp.DockedWith is not { } other
                || Transform(other).GridUid != target))
            return false;

        foreach (var port in ports)
            _docking.Undock(port);

        return _shuttles.TryFTLProximity(courier, mission.Destination);
    }

    internal bool Transfer(EntityUid station, EntityUid shuttle)
    {
        if (!_missions.TryGetValue(station, out var mission) || mission.Stage != Phase.Research
            || _emergency.GetCentcommGrid(station) != mission.Destination || !HasIntake(mission.Destination)
            || _stations.GetLargestGrid(station) is not { } target || shuttle == target || shuttle == mission.Courier
            || !HasComp<ShuttleComponent>(shuttle) || HasComp<EmergencyShuttleComponent>(shuttle)
            || HasComp<CargoShuttleComponent>(shuttle) || HasComp<ArrivalsShuttleComponent>(shuttle)
            || _stations.GetOwningStation(shuttle) != null || Transform(shuttle).MapUid != Transform(target).MapUid
            || !_shuttles.CanFTL(shuttle, out _))
            return false;

        var consoles = new HashSet<Entity<ShuttleConsoleComponent, ApcPowerReceiverComponent>>();
        _lookup.GetChildEntities(shuttle, consoles);
        if (!consoles.Any(console => console.Comp2.Powered && Transform(console.Owner).Anchored))
            return false;

        var manifest = new HashSet<EntityUid>();
        foreach (var artifact in mission.Pending)
        {
            if (!mission.Studied.Contains(artifact) || !TryComp(artifact, out TransformComponent? xform)
                || xform.GridUid != shuttle || !TryReadCrate(xform.ParentUid, out var item, out var report)
                || item != artifact || !manifest.Add(report) || mission.Reports.Contains(report))
                return false;
        }

        return Dock(shuttle, mission.Destination);
    }

    private void OnUnlocked(Entity<XenoArtifactComponent> ent, ref ArtifactUnlockingFinishedEvent args)
    {
        if (args.UnlockedNode == null)
            return;

        foreach (var mission in _missions.Values)
        {
            if (mission.Pending.Contains(ent.Owner))
                mission.Studied.Add(ent.Owner);
        }
    }
}
