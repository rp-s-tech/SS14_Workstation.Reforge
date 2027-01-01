#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.CentCom;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Components;
using Content.Shared.Station.Systems;
using Content.Shared.Workstation.CentCom;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class OperatorConsoleTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestOperatorStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    private const string OperatorJob = "WorkstationCentComOperator";
    private const string OperatorCard = "WorkstationCentComOperatorIDCard";
    private EntityCoordinates CrewPosition => new(TestMap!.Grid.Owner, 0.5f, 0.5f);

    private EntityUid Actor(string job, string? card = null)
    {
        var user = SSpawnAtPosition("MobHuman", CrewPosition);
        var inventory = Server.System<InventorySystem>();
        var uniform = SSpawnAtPosition("ClothingUniformJumpsuitColorGrey", CrewPosition);
        Assert.That(inventory.TryEquip(user, uniform, "jumpsuit"), Is.True);
        AssignJob(user, job);
        if (card != null)
            EquipCard(user, card);
        return user;
    }

    private void AssignJob(EntityUid user, string job)
    {
        var minds = Server.System<SharedMindSystem>();
        var mind = minds.CreateMind(null);
        minds.TransferTo(mind, user, mind: mind);
        Server.System<SharedRoleSystem>().MindAddJobRole(mind.Owner, silent: true, jobPrototype: job);
    }

    private void EquipCard(EntityUid actor, string prototype)
    {
        var card = SSpawnAtPosition(prototype, CrewPosition);
        Assert.That(Server.System<InventorySystem>().TryEquip(actor, card, "id"), Is.True);
    }

    private EntityUid Device(string prototype, EntityUid? station = null, int x = 1)
    {
        var position = new EntityCoordinates(TestMap!.Grid.Owner, x + 0.5f, 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, position, TestMap.Tile.Tile);
        var device = SSpawnAtPosition(prototype, position);
        SComp<ApcPowerReceiverComponent>(device).Powered = true;
        if (station is { } owner)
        {
            var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(device);
            Server.System<ServerStationSystem>().SetStation((device, tracker), owner);
        }
        return device;
    }

    private EntityUid StationWithRoute()
    {
        // The pool disables automatic emergency shuttles. Use the same test grid as
        // a shared destination, without loading a second copy of the complete map.
        var station = SSpawn("TestOperatorStation");
        var route = SEntMan.EnsureComponent<StationCentcommComponent>(station);
        route.MapEntity = TestMap!.MapUid;
        route.Entity = TestMap.Grid.Owner;
        return station;
    }

    [Test]
    public async Task OperatorMustHaveBothTheJobAndCurrentCredentials()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var operators = Server.System<OperatorSystem>();
            var inventory = Server.System<InventorySystem>();
            Assert.That(operators.IsOperator(Actor("Passenger", OperatorCard)), Is.False);
            var user = Actor(OperatorJob);
            Assert.That(operators.IsOperator(user), Is.False);
            EquipCard(user, "CaptainIDCard");
            Assert.That(operators.IsOperator(user), Is.False);
            Assert.That(inventory.TryUnequip(user, "id"), Is.True);
            EquipCard(user, OperatorCard);
            Assert.That(operators.IsOperator(user), Is.True);
            Assert.That(inventory.TryUnequip(user, "id", out var removed), Is.True);
            Assert.That(operators.IsOperator(user), Is.False);
            Assert.That(Server.System<SharedHandsSystem>().TryPickup(user, removed!.Value), Is.True);
            Assert.That(operators.IsOperator(user), Is.False);
        });
    }

    [Test]
    public async Task BridgeAccessIsLocalAndRevokedImmediately()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<WorkstationCentComConsoleSystem>();
            var station = SSpawn("TestOperatorStation");
            var other = SSpawn("TestOperatorStation");
            var bridge = Device("ComputerComms", station);
            var captain = Actor("Captain", "CaptainIDCard");
            var refresh = new WorkstationCentComMessage(CentComAction.Refresh, NetEntity.Invalid);
            Assert.That(system.CanUse(bridge, captain, station), Is.True);
            Assert.That(system.CanUse(bridge, captain, other), Is.False);
            Assert.That(system.CanUse(Device("SyndicateComputerComms", station, -1), captain, station), Is.False);
            Assert.That(system.Handle(bridge, Actor("Passenger", "PassengerIDCard"), refresh), Is.Null);
            var state = system.Handle(bridge, captain, refresh);
            Assert.That(state, Is.Not.Null);
            Assert.That(state!.IsOperator, Is.False);
            Assert.That(state.Selected, Is.EqualTo(SEntMan.GetNetEntity(station)));
            Assert.That(state.Stations.Select(s => s.Id), Does.Not.Contain(SEntMan.GetNetEntity(other)));

            var receiver = SComp<ApcPowerReceiverComponent>(bridge);
            receiver.Powered = false;
            Assert.That(system.Handle(bridge, captain, refresh), Is.Null);
            receiver.Powered = true;
            Assert.That(Server.System<InventorySystem>().TryUnequip(captain, "id"), Is.True);
            Assert.That(system.Handle(bridge, captain, refresh), Is.Null);
        });
    }

    [Test]
    public async Task ReportsAndRepliesFollowTheSelectedStationAndOrder()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<WorkstationCentComConsoleSystem>();
            var goals = Server.System<StationGoalSystem>();
            var station = StationWithRoute();
            var other = StationWithRoute();
            var id = SEntMan.GetNetEntity(station);
            var otherId = SEntMan.GetNetEntity(other);
            var bridge = Device("ComputerComms", station);
            var desk = Device("WorkstationCentComConsole", x: -1);
            var captain = Actor("Captain", "CaptainPDA");
            var officer = Server.System<StationSpawningSystem>().SpawnPlayerMob(
                CrewPosition, OperatorJob, new HumanoidCharacterProfile(), station: null);
            AssignJob(officer, OperatorJob);
            Assert.That(Server.System<OperatorSystem>().IsOperator(officer), Is.True);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.SendGoal(other, "StationGoalZoo"), Is.True);

            var refresh = new WorkstationCentComMessage(CentComAction.Refresh, NetEntity.Invalid);
            var order = goals.GetCurrentOrderId(station);
            var otherOrder = goals.GetCurrentOrderId(other);
            Assert.That(system.Handle(bridge, captain, refresh)?.OrderId, Is.EqualTo(order));
            const string text = "Вольер готов.";
            Assert.That(system.Handle(bridge, captain, new(CentComAction.Report, otherId, text, orderId: otherOrder))
                ?.Succeeded, Is.Null);
            Assert.That(system.Handle(bridge, captain, new(CentComAction.Report, id, text, orderId: otherOrder))
                ?.Succeeded, Is.Null);
            Assert.That(goals.GetHistory(station).Any(e => e.Kind == StationGoalEntryKind.Report), Is.False);
            Assert.That(system.Handle(bridge, captain, new(CentComAction.Report, id, text, orderId: order))
                ?.Succeeded, Is.EqualTo(CentComAction.Report));
            var report = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Report);
            Assert.That(report.Text, Is.EqualTo(text));
            Assert.That(report.Signature, Is.EqualTo(goals.GetSignature(captain)));

            Assert.That(system.Handle(desk, officer, refresh)?.Selected, Is.Null);
            var remote = system.Handle(desk, officer, new(CentComAction.Select, otherId));
            Assert.That(remote?.OrderId, Is.EqualTo(otherOrder));
            Assert.That(remote!.ReportIds, Is.Empty);
            Assert.That(remote.History.Any(line => line.Contains(text)), Is.False);
            var reply = new WorkstationCentComMessage(CentComAction.Reply, id, "Принято.", report.Id, order);
            Assert.That(system.Handle(bridge, captain, reply)?.Succeeded, Is.Null);
            Assert.That(system.Handle(desk, officer, reply)?.Succeeded, Is.Null);
            Assert.That(goals.GetHistory(station).Any(e => e.Kind == StationGoalEntryKind.Reply), Is.False);
            var selected = system.Handle(desk, officer, new(CentComAction.Select, id));
            Assert.That(selected?.ReportIds, Does.Contain(report.Id));
            var sent = system.Handle(desk, officer, reply);
            Assert.That(sent?.Succeeded, Is.EqualTo(CentComAction.Reply));
            Assert.That(sent!.ReportIds, Is.Empty);
            var answer = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Reply);
            Assert.That(answer.ReportId, Is.EqualTo(report.Id));
            Assert.That(answer.Signature, Is.EqualTo(goals.GetSignature(officer)));
            Assert.That(sent.DocumentIds, Is.EquivalentTo(new[] { answer.Id }));
            Assert.That(system.Handle(bridge, captain, refresh)?.DocumentIds, Is.EquivalentTo(new[] { report.Id }));
            var reprint = new WorkstationCentComMessage(CentComAction.Reprint, id, reportId: report.Id, orderId: order);
            Assert.That(system.Handle(desk, officer, reprint)?.Succeeded, Is.Null);
            Assert.That(system.Handle(bridge, captain, reprint)?.Succeeded, Is.EqualTo(CentComAction.Reprint));
            Assert.That(goals.GetHistory(other).Any(e =>
                e.Kind is StationGoalEntryKind.Report or StationGoalEntryKind.Reply), Is.False);
            SDeleteNow(officer);
        });
    }

    [Test]
    public async Task ResponseRequestRequiresApprovalAndDispatchesOnlyOnce()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<WorkstationCentComConsoleSystem>();
            var response = Server.System<ResponseSystem>();
            var station = StationWithRoute();
            var other = StationWithRoute();
            var id = SEntMan.GetNetEntity(station);
            var desk = Device("WorkstationCentComConsole");
            var officer = Actor(OperatorJob, OperatorCard);
            var marker = SComp<ResponseMarkerComponent>(SSpawnAtPosition("ERTSpawnerLeader", CrewPosition));
            Assert.That(response.Dispatch(station, false), Is.Zero);
            var selected = system.Handle(desk, officer, new(CentComAction.Select, id));
            Assert.That(selected?.Selected, Is.EqualTo(id));
            var request = new WorkstationCentComMessage(CentComAction.RequestResponse, id,
                "Нужна помощь с эвакуацией.", orderId: selected!.OrderId);
            Assert.That(system.Handle(desk, officer, request)?.Succeeded, Is.EqualTo(CentComAction.RequestResponse));
            Assert.That(system.Handle(desk, officer, request)?.Succeeded, Is.Null);
            Assert.That(marker.Used, Is.False);
            Assert.That(response.Dispatch(other, false), Is.Zero);
            Assert.That(response.Dispatch(station, true), Is.Zero);
            Assert.That(response.Dispatch(station, false), Is.EqualTo(1));
            Assert.That(marker.Used, Is.True);

            // A new marker must not allow the same request to release another team.
            SSpawnAtPosition("ERTSpawnerEngineering", CrewPosition);
            Assert.That(response.Dispatch(station, false), Is.Zero);
        });
    }

    [Test]
    public async Task OperatorSelectionIsPerUserAndDoesNotFollowDeletedStation()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<WorkstationCentComConsoleSystem>();
            var station = StationWithRoute();
            var other = StationWithRoute();
            var unrelated = SSpawn("TestOperatorStation");
            var desk = Device("WorkstationCentComConsole");
            var first = Actor(OperatorJob, OperatorCard);
            var second = Actor(OperatorJob, OperatorCard);
            var id = SEntMan.GetNetEntity(station);
            var otherId = SEntMan.GetNetEntity(other);
            var refresh = new WorkstationCentComMessage(CentComAction.Refresh, NetEntity.Invalid);
            Assert.That(system.CanUse(desk, first, station), Is.True);
            Assert.That(system.CanUse(desk, first, unrelated), Is.False);
            Assert.That(system.Handle(desk, Actor("Captain", "CaptainIDCard"), refresh), Is.Null);

            var choices = system.Handle(desk, first, refresh);
            Assert.That(choices, Is.Not.Null);
            Assert.That(choices!.IsOperator, Is.True);
            Assert.That(choices.Selected, Is.Null);
            Assert.That(choices.Stations.Select(s => s.Id), Is.EquivalentTo(new[] { id, otherId }));
            Assert.That(system.Handle(desk, first, new(CentComAction.Select, id))?.Selected, Is.EqualTo(id));
            Assert.That(system.Handle(desk, second, refresh)?.Selected, Is.Null);
            Assert.That(system.Handle(desk, second, new(CentComAction.Select, otherId))?.Selected, Is.EqualTo(otherId));

            SDeleteNow(station);
            var result = system.Handle(desk, first, new(CentComAction.Announce, id, "Test"));
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Succeeded, Is.Null);
            Assert.That(result.Selected, Is.Null);
            Assert.That(result.Stations.Select(s => s.Id), Is.EquivalentTo(new[] { otherId }));
            Assert.That(system.Handle(desk, second, new(CentComAction.Refresh, otherId))?.Selected, Is.EqualTo(otherId));
            Assert.That(Server.System<InventorySystem>().TryUnequip(second, "id"), Is.True);
            Assert.That(system.Handle(desk, second, refresh), Is.Null);
        });
    }
}
