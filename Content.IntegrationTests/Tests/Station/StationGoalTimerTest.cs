using Content.IntegrationTests.Fixtures;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Fax.Components;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Station;

public sealed class StationGoalTimerTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestStationGoalNoCentcomm
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    [Test]
    public async Task OrderIsAnnouncedBeforePrintingAndCancellationIsLocal()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<StationGoalSystem>();
            var station = SSpawn("TestStationGoalNoCentcomm");
            var other = SSpawn("TestStationGoalNoCentcomm");
            var fax = SSpawnAtPosition("FaxMachineCaptain", TestMap!.GridCoords);
            var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(fax);
            Server.System<ServerStationSystem>().SetStation((fax, tracker), station);
            var queue = SComp<FaxMachineComponent>(fax).PrintingQueue;

            var start = SGameTiming.CurTime;
            Assert.That(system.TryScheduleGoal(other, "Bagel", 0), Is.False);
            Assert.That(system.TryScheduleGoal(other, "Bagel", 1), Is.True);
            Assert.That(system.TryScheduleGoal(station, "Bagel", 1), Is.True);
            Assert.That(system.TryScheduleGoal(station, "Bagel", 1), Is.False);
            system.UpdateScheduledGoals(start + TimeSpan.FromMinutes(1));
            Assert.That(system.TryGetGoal(station, out var id, out _, out var sent), Is.True);
            Assert.That(sent, Is.False);
            Assert.That(system.ReprintGoal(station), Is.False);
            Assert.That(system.DisableGoal(other), Is.True);

            var due = start + TimeSpan.FromMinutes(3);
            system.UpdateScheduledGoals(due - TimeSpan.FromTicks(1));
            Assert.That(queue, Is.Empty);
            system.UpdateScheduledGoals(due);
            Assert.That(system.TryGetGoal(station, out var issued, out var status, out sent), Is.True);
            Assert.That(issued, Is.EqualTo(id));
            Assert.That(sent, Is.True);
            Assert.That(status.Queued, Is.Positive);
            Assert.That(system.TryGetGoal(other, out _, out _, out _), Is.False);

            system.UpdateScheduledGoals(due + TimeSpan.FromMinutes(1));
            Assert.That(queue.Count, Is.EqualTo(status.Queued));
        });
    }
}
