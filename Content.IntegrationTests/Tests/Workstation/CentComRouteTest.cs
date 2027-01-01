#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.GameTicking;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Server.Workstation.CentCom;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Nuke;
using Content.Shared.Shuttles.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Workstation;

[TestFixture]
[TestOf(typeof(EmergencyShuttleSystem))]
public sealed class CentComRouteTest : GameTest
{
    public override PoolSettings PoolSettings => new() { DummyTicker = true };

    [Test]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GameMap), "Saltern")]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GameDummyTicker), false)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GridFill), true)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.EmergencyShuttleEnabled), true)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.EmergencyShuttleDockTime), 4f)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.FTLStartupTime), 1f)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.FTLTravelTime), 6f)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.FTLArrivalTime), 2f)]
    [EnsureCVar(Side.Server, typeof(WorkstationCentComCVars), nameof(WorkstationCentComCVars.Enabled), true)]
    public async Task SharedDestinationSurvivesEvacuationAndResetsNextRound()
    {
        var ticker = Server.System<ServerGameTicker>();
        var evacuation = Server.System<EmergencyShuttleSystem>();
        await Server.WaitPost(() => ticker.RestartRound());
        await Pair.RunTicksSync(25);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));

        var (station, destination) = SEntMan.AllComponentsList<StationCentcommComponent>().Single();
        var stationGrid = Server.System<ServerStationSystem>().GetLargestGrid(station)!.Value;
        var grid = evacuation.GetCentcommGrid(station)!.Value;
        var map = evacuation.GetCentcommMaps().Single();
        var shuttle = SComp<StationEmergencyShuttleComponent>(station).EmergencyShuttle!.Value;
        Assert.That(destination.Map, Is.EqualTo(new ResPath("/Maps/centcomm.yml")));
        Assert.That(destination.LoadedMapPath, Is.EqualTo(new ResPath("/Maps/Workstation/centcomm.yml")));
        Assert.That(Server.Transform(grid).MapUid, Is.EqualTo(map));
        Assert.That(Server.Transform(shuttle).MapUid, Is.EqualTo(map));
        Assert.That(Server.System<SharedMapSystem>().IsPaused(map), Is.False);

        // Two escape pods, arrivals and ERT must all occupy different docks before evacuation.
        var filled = SEntMan.AllComponentsList<GridFillComponent>()
            .Where(port => Server.Transform(port.Uid).GridUid == grid)
            .Select(port => GetDockedGrid(port.Uid))
            .ToArray();
        Assert.That(filled, Has.Length.EqualTo(4));
        Assert.That(filled, Is.Unique);
        foreach (var attached in filled)
        {
            Assert.That(attached, Is.Not.EqualTo(grid));
            Assert.That(Server.Transform(attached).MapUid, Is.EqualTo(map));
        }

        // A live setting change must not split an existing route between stations.
        await OverrideCVar(Side.Server, WorkstationCentComCVars.Enabled, false);
        await Server.WaitAssertion(() =>
        {
            var other = SSpawnAtPosition("TestStation", Server.Transform(stationGrid).Coordinates);
            var shared = SEntMan.EnsureComponent<StationCentcommComponent>(other);
            Assert.That(shared.LoadedMapPath, Is.EqualTo(destination.LoadedMapPath));
            Assert.That(evacuation.GetCentcommGrid(other), Is.EqualTo(grid));
            Assert.That(evacuation.GetCentcommMaps(), Is.EquivalentTo(new[] { map }));
            SEntMan.DeleteEntity(other);
        });
        await Pair.RunTicksSync(2);
        Assert.That(evacuation.GetCentcommGrid(station), Is.EqualTo(grid));

        evacuation.TransitTime = Server.System<ShuttleSystem>().DefaultTravelTime;
        await Pair.WaitCommand("callshuttle 0:02");
        await Pair.RunSeconds(3);
        Assert.That(DockedGrids(shuttle), Does.Contain(stationGrid));

        // Put a real authentication disk aboard and follow the same entity across both map changes.
        var console = SEntMan.AllComponentsList<EmergencyShuttleConsoleComponent>()
            .First(entry => Server.Transform(entry.Uid).GridUid == shuttle).Uid;
        EntityUid disk = default;
        await Server.WaitAssertion(() =>
        {
            disk = SSpawnAtPosition("NukeDisk", Server.Transform(console).Coordinates);
            Assert.That(SEntMan.HasComponent<NukeDiskComponent>(disk), Is.True);
            Assert.That(evacuation.IsTargetEscaping(disk), Is.True);
        });
        Assert.That(Server.Transform(disk).MapUid, Is.EqualTo(Server.Transform(stationGrid).MapUid));
        await Pair.RunSeconds(4);
        Assert.That(DockedGrids(shuttle), Is.Empty);
        var transit = Server.Transform(shuttle).MapUid!.Value;
        Assert.That(SEntMan.HasComponent<FTLMapComponent>(transit), Is.True);
        Assert.That(Server.Transform(disk).MapUid, Is.EqualTo(transit));

        await Pair.RunSeconds(evacuation.TransitTime);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PostRound));
        Assert.That(DockedGrids(shuttle), Does.Contain(grid));
        Assert.That(Server.Transform(disk).GridUid, Is.EqualTo(shuttle));
        Assert.That(Server.Transform(disk).MapUid, Is.EqualTo(map));
        Assert.That(evacuation.GetCentcommMaps(), Is.EquivalentTo(new[] { map }));

        // The next round must honor the new setting without retaining the previous map or its children.
        await OverrideCVar(Side.Server, CCVars.GameMap, "Empty");
        await OverrideCVar(Side.Server, CCVars.GridFill, false);
        await Server.WaitPost(() => ticker.RestartRound());
        await Pair.RunTicksSync(25);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
        foreach (var uid in filled.Concat(new[] { grid, map, shuttle, disk, transit }))
            Assert.That(SEntMan.Deleted(uid), Is.True, $"Entity {uid} survived round cleanup");

        var (nextStation, fallback) = SEntMan.AllComponentsList<StationCentcommComponent>().Single();
        Assert.That(fallback.LoadedMapPath, Is.EqualTo(new ResPath("/Maps/centcomm.yml")));
        Assert.That(evacuation.GetCentcommGrid(nextStation), Is.Not.Null);
        Assert.That(evacuation.GetCentcommMaps(), Has.Count.EqualTo(1));

        // Finish the live round before the pool restores its dummy ticker.
        await OverrideCVar(Side.Server, CCVars.GameLobbyEnabled, true);
        await Server.WaitPost(() => ticker.RestartRound());
        await Pair.RunTicksSync(2);
        Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));
        Assert.That(evacuation.GetCentcommMaps(), Is.Empty);
    }

    private EntityUid[] DockedGrids(EntityUid shuttle)
    {
        return SEntMan.AllComponentsList<DockingComponent>()
            .Where(port => Server.Transform(port.Uid).GridUid == shuttle && port.Component.Docked)
            .Select(port => GetDockedGrid(port.Uid))
            .ToArray();
    }

    private EntityUid GetDockedGrid(EntityUid port)
    {
        var partner = SComp<DockingComponent>(port).DockedWith;
        Assert.That(partner, Is.Not.Null, $"Dock {port} is empty");
        var peer = partner!.Value;
        Assert.That(SComp<DockingComponent>(peer).DockedWith, Is.EqualTo(port));
        return Server.Transform(peer).GridUid!.Value;
    }
}
