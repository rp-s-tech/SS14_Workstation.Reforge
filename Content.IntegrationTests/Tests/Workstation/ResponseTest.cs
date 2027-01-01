using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.CentCom;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Labels.EntitySystems;
using Content.Shared.Paper;
using Content.Shared.Storage.Components;
using Content.Shared.Xenoarchaeology.Artifact;
using Content.Shared.Xenoarchaeology.Artifact.Components;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class ResponseTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestResponseStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    [Test]
    public async Task UnauthorizedRequestCannotReleaseResponders()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var response = Server.System<ResponseSystem>();
            var station = SSpawn("TestResponseStation");
            var cc = SEntMan.EnsureComponent<StationCentcommComponent>(station);
            cc.Entity = map.Grid.Owner;
            cc.MapEntity = map.MapUid;
            var marker = SSpawnAtPosition("ERTSpawnerLeader", map.GridCoords);
            var user = SSpawnAtPosition("MobHuman", map.GridCoords);
            Assert.That(response.TryRequest(marker, user, station, "Help"), Is.False);
            Assert.That(response.TryRequest(marker, user, station, "  "), Is.False);
            Assert.That(response.TryRequest(marker, user, station, new string('x', 257)), Is.False);
            Assert.That(response.Dispatch(station, false), Is.Zero);
            Assert.That(response.Dispatch(station, true), Is.Zero);
            Assert.That(SComp<ResponseMarkerComponent>(marker).Used, Is.False);
        });
    }

    [Test]
    public async Task CourierLeavesReservedPortAloneAndCancellationStopsRetries()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var response = Server.System<ResponseSystem>();
            var grid = map.Grid.Owner;
            Server.System<SharedMapSystem>().SetTile(grid, map.Grid.Comp, new Vector2i(1, 0), map.Tile.Tile);
            var station = SSpawn("TestResponseStation");
            Server.System<ServerStationSystem>().AddGridToStation(station, grid);
            var cc = SEntMan.EnsureComponent<StationCentcommComponent>(station);
            cc.Entity = grid;
            cc.MapEntity = map.MapUid;
            SSpawnAtPosition("WorkstationArtifactIntake", new EntityCoordinates(grid, 1.5f, 0.5f));
            var dock = SSpawnAtPosition("AirlockGlassShuttle", new EntityCoordinates(grid, 0.5f, 0.5f));
            SEntMan.EnsureComponent<PriorityDockComponent>(dock);

            var start = SGameTiming.CurTime;
            Assert.That(goals.SendGoal(station, "StationGoalMultiOne"), Is.True);
            response.Advance(start + TimeSpan.FromMinutes(5));
            Assert.That(SComp<DockingComponent>(dock).Docked, Is.False);
            Assert.That(goals.DisableGoal(station), Is.True);
            SEntMan.RemoveComponent<PriorityDockComponent>(dock);
            response.Advance(start + TimeSpan.FromMinutes(6));
            Assert.That(SComp<DockingComponent>(dock).Docked, Is.False);
        });
    }

    [Test]
    public async Task CourierRetriesThenOnlyAcceptsStudiedShipmentWithSeparateReports()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var response = Server.System<ResponseSystem>();
            var maps = Server.System<SharedMapSystem>();
            var grid = map.Grid.Owner;
            for (var x = 1; x <= 3; x++)
                maps.SetTile(grid, map.Grid.Comp, new Vector2i(x, 0), map.Tile.Tile);

            var station = SSpawn("TestResponseStation");
            Server.System<ServerStationSystem>().AddGridToStation(station, grid);
            var cc = SEntMan.EnsureComponent<StationCentcommComponent>(station);
            cc.Entity = grid;
            cc.MapEntity = map.MapUid;
            var terminal = SSpawnAtPosition("WorkstationArtifactIntake", new EntityCoordinates(grid, 2.5f, 0.5f));
            var now = SGameTiming.CurTime;
            Assert.That(goals.SendGoal(station, "StationGoalMultiOne"), Is.True);
            response.Advance(now + TimeSpan.FromMinutes(5)); // No port yet.
            var dock = SSpawnAtPosition("AirlockGlassShuttle", new EntityCoordinates(grid, 0.5f, 0.5f));
            Assert.That(goals.ReprintGoal(station), Is.True);
            response.Advance(now + TimeSpan.FromMinutes(6));
            var attached = SComp<DockingComponent>(dock).DockedWith;
            Assert.That(attached, Is.Not.Null);
            var courier = SComp<TransformComponent>(attached!.Value).GridUid!.Value;
            var artifacts = new HashSet<Entity<XenoArtifactComponent>>();
            Server.System<EntityLookupSystem>().GetChildEntities(courier, artifacts);
            Assert.That(artifacts.Count, Is.InRange(2, 4));
            Assert.That(response.Transfer(station, courier), Is.False);
            response.Advance(now + TimeSpan.FromMinutes(11));
            response.Advance(now + TimeSpan.FromMinutes(15.5));
            response.Advance(now + TimeSpan.FromMinutes(16));
            Assert.That(SComp<DockingComponent>(dock).Docked, Is.True, "Never fly off with the specimens still aboard.");

            var containers = Server.System<SharedContainerSystem>();
            var slots = Server.System<ItemSlotsSystem>();
            var science = Server.System<SharedXenoArtifactSystem>();
            var pos = new EntityCoordinates(grid, 3.5f, 0.5f);
            foreach (var artifact in artifacts)
            {
                var crate = SSpawnAtPosition("CrateArtifactContainer", pos);
                var storage = SComp<EntityStorageComponent>(crate);
                Assert.That(containers.Insert(artifact.Owner, storage.Contents), Is.True);
                Assert.That(response.TryReadCrate(crate, out _, out _), Is.False);
                var paper = SSpawnAtPosition("Paper", pos);
                Assert.That(slots.TryInsert(crate, LabelSystem.ContainerName, paper, null), Is.True);
                SComp<PaperComponent>(paper).Content = "Sample\n  \nResult";
                Assert.That(response.TryReadCrate(crate, out _, out _), Is.False);
                SComp<PaperComponent>(paper).Content = "Sample\nTrigger\nResult";
                Assert.That(response.TryReadCrate(crate, out var item, out var report), Is.True);
                Assert.That(item, Is.EqualTo(artifact.Owner));
                Assert.That(report, Is.EqualTo(paper));
                Assert.That(response.Scan(terminal), Is.Zero, "A report alone is insufficient.");

                var node = science.GetAllNodes(artifact).First();
                Assert.That(node.Comp.TriggerTip?.Id, Does.StartWith("ent-"));
                Assert.That(science.GetTriggerTip(node.Comp), Is.Not.Empty.And.Not.StartWith("ent-"));
                science.SetNodeUnlocked(artifact, node);
                var finished = new ArtifactUnlockingFinishedEvent(node.Owner);
                SEntMan.EventBus.RaiseLocalEvent(artifact.Owner, ref finished);
                Assert.That(response.Scan(terminal), Is.EqualTo(1));
                Assert.That(response.Scan(terminal), Is.Zero);
                SEntMan.DeleteEntity(crate);
            }
        });

        // Flush the events caused by unloading and deleting the accepted containers.
        await Pair.RunUntilSynced();
    }
}
