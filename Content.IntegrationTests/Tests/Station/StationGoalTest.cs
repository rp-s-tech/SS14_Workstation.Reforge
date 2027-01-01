using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Fax;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Fax.Components;
using Content.Shared.Paper;
using Content.Shared.Station.Components;
using Robust.Shared.Console;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Station;

public sealed class StationGoalTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestStationGoalStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    private EntityUid SpawnFax(EntityUid station, string prototype = "FaxMachineCaptain")
    {
        var uid = SSpawnAtPosition(prototype, TestMap!.GridCoords);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(uid);
        Server.System<ServerStationSystem>().SetStation((uid, tracker), station);
        return uid;
    }

    [Test]
    public async Task GoalCatalogAndFilters()
    {
        await Server.WaitAssertion(() =>
        {
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var catalog = SProtoMan.EnumeratePrototypes<StationGoalPrototype>().ToArray();
            Assert.That(catalog.Length, Is.GreaterThanOrEqualTo(21));
            foreach (var goal in catalog)
            {
                Assert.That(goal.Pages, Is.Not.Empty, goal.ID);
                Assert.That(goal.MaxPlayers, Is.GreaterThanOrEqualTo(goal.MinPlayers), goal.ID);
                Assert.That(loc.HasString(goal.Announcement), Is.True, goal.ID);
                foreach (var key in goal.Pages)
                {
                    Assert.That(loc.HasString(key), Is.True, goal.ID);
                    var page = loc.GetString(key, ("station", "Atlas"));
                    Assert.That(page, Is.Not.Empty, goal.ID);
                    Assert.That(page.Length, Is.LessThanOrEqualTo(10000), goal.ID);
                }
            }

            ProtoId<StationGoalPrototype> zooId = "StationGoalZoo";
            var zoo = SProtoMan.Index(zooId);
            Assert.That(zoo.CanSelect("Bagel", 0), Is.False);
            Assert.That(zoo.CanSelect("Bagel", 1), Is.True);
            Assert.That(zoo.CanSelect("Relic", 1), Is.False);
        });
    }

    [Test]
    public async Task CommandsTargetOnlyTheSelectedStationAndCancelOnlyItsOrders()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var console = Server.ResolveDependency<IConsoleHost>();
            var goals = Server.System<StationGoalSystem>();
            var delivery = Server.System<StationGoalFaxSystem>();
            var station = SSpawn("TestStationGoalStation");
            var second = SSpawn("TestStationGoalStation");
            var stationId = SEntMan.GetNetEntity(station);
            var bridge = SComp<FaxMachineComponent>(SpawnFax(station));
            bridge.FaxName = "Bridge";
            var boardroom = SComp<FaxMachineComponent>(SpawnFax(station));
            boardroom.FaxName = "Boardroom";
            var ordinary = SComp<FaxMachineComponent>(SpawnFax(station, "FaxMachineBase"));
            ordinary.FaxName = "Captain";
            var syndicate = SComp<FaxMachineComponent>(SpawnFax(station, "FaxMachineSyndie"));
            var other = SComp<FaxMachineComponent>(SpawnFax(second));
            var unrelated = new FaxPrintout("A different document", "Report");
            bridge.PrintingQueue.Enqueue(unrelated);

            console.ExecuteCommand($"sendstationgoal StationGoalShuttle {stationId}");
            console.ExecuteCommand($"stationgoal {stationId}");
            Assert.That(goals.TryGetGoal(station, out var id, out var status, out var sent), Is.True);
            Assert.That(id, Is.EqualTo("StationGoalShuttle"));
            Assert.That(sent, Is.True);
            Assert.That(status, Is.EqualTo(new FaxDeliveryStatus(4, 0, 0, 2)));
            Assert.That(goals.TryGetGoal(second, out _, out _, out _), Is.False);
            Assert.That(ordinary.PrintingQueue, Is.Empty);
            Assert.That(syndicate.PrintingQueue, Is.Empty);
            Assert.That(other.PrintingQueue, Is.Empty);

            console.ExecuteCommand($"sendstationgoal StationGoalShuttle {stationId}");
            console.ExecuteCommand($"reprintstationgoal {stationId}");
            Assert.That(bridge.PrintingQueue.Count, Is.EqualTo(3));
            Assert.That(boardroom.PrintingQueue.Count, Is.EqualTo(2));
            Assert.That(boardroom.PrintingQueue.First().Content, Is.Not.EqualTo(boardroom.PrintingQueue.Last().Content));
            Assert.That(bridge.PrintingQueue.Skip(1).Select(p => p.Content),
                Is.EqualTo(boardroom.PrintingQueue.Select(p => p.Content)));

            Assert.That(goals.SendGoal(second, "StationGoalZoo"), Is.True);
            console.ExecuteCommand($"disablestationgoal {stationId}");
            Assert.That(goals.ReprintGoal(station), Is.False);
            Assert.That(delivery.GetStatus(station), Is.EqualTo(default(FaxDeliveryStatus)));
            Assert.That(boardroom.PrintingQueue, Is.Empty);
            Assert.That(bridge.PrintingQueue.Single(), Is.SameAs(unrelated));
            Assert.That(other.PrintingQueue.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task PowerLossDefersPrintingAndReprintKeepsTheOriginalOrder()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var delivery = Server.System<StationGoalFaxSystem>();
            var printer = Server.System<FaxSystem>();
            var station = SSpawn("TestStationGoalStation");
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(delivery.GetStatus(station), Is.EqualTo(new FaxDeliveryStatus(0, 0, 1, 0)));

            var uid = SpawnFax(station);
            var fax = SComp<FaxMachineComponent>(uid);
            var receiver = SComp<ApcPowerReceiverComponent>(uid);
            receiver.Powered = false;
            Assert.That(goals.ReprintGoal(station), Is.True);
            var job = fax.PrintingQueue.Single();
            Assert.That(job.Content, Does.Contain("Atlas"));
            printer.Update(fax.PrintingTime);
            printer.Update(fax.PrintingTime);
            Assert.That(delivery.GetStatus(station), Is.EqualTo(new FaxDeliveryStatus(1, 0, 0, 1)));

            receiver.Powered = true;
            printer.Update(0f);
            printer.Update(fax.PrintingTime);
            Assert.That(delivery.GetStatus(station), Is.EqualTo(new FaxDeliveryStatus(0, 1, 0, 1)));
            var paper = SEntMan.EntityQuery<PaperComponent>().Single(p => p.Content == job.Content);
            Assert.That(paper.EditingDisabled, Is.True);
            Assert.That(paper.StampState, Is.EqualTo("paper_stamp-centcom"));
            Assert.That(paper.StampedBy, Is.Not.Empty);

            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(fax.PrintingQueue, Is.Empty);
            Assert.That(goals.ReprintGoal(station), Is.True);
            Assert.That(fax.PrintingQueue.Single().Content, Is.EqualTo(job.Content));
        });
    }

    [Test]
    public async Task MovedFaxCannotPrintAnotherStationsOrder()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var delivery = Server.System<StationGoalFaxSystem>();
            var printer = Server.System<FaxSystem>();
            var station = SSpawn("TestStationGoalStation");
            var uid = SpawnFax(station);
            var fax = SComp<FaxMachineComponent>(uid);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            var job = fax.PrintingQueue.Single();

            Server.System<ServerStationSystem>().SetStation(uid, SSpawn("TestStationGoalStation"));
            SComp<ApcPowerReceiverComponent>(uid).Powered = true;
            printer.Update(0f);
            printer.Update(fax.PrintingTime);
            Assert.That(fax.PrintingQueue, Is.Empty);
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Any(p => p.Content == job.Content), Is.False);
            Assert.That(delivery.GetStatus(station), Is.EqualTo(new FaxDeliveryStatus(0, 0, 1, 0)));
        });
    }
}
