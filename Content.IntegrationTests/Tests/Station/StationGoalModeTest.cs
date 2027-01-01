using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Workstation.StationGoals;

namespace Content.IntegrationTests.Tests.Station;

public sealed class StationGoalModeTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestStationGoalModeStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    [Test]
    public async Task DefaultModesScheduleOnlyForAllowedPresets()
    {
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestStationGoalModeStation");
            foreach (var preset in new[] { "Sandbox", "Deathmatch", "Nukeops" })
                Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 1, preset), Is.False, preset);

            Assert.That(goals.TryGetGoal(station, out _, out _, out _), Is.False);
            foreach (var preset in new[] { "Extended", "Greenshift", "Dynamic", "Secret", "Traitor" })
            {
                Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 1, preset), Is.True, preset);
                Assert.That(goals.DisableGoal(station), Is.True);
            }
        });
    }

    [Test]
    [EnsureCVar(Side.Server, typeof(StationGoalCVars), nameof(StationGoalCVars.AllowedPresets), "Sandbox")]
    [EnsureCVar(Side.Server, typeof(StationGoalCVars), nameof(StationGoalCVars.MinPlayers), 2)]
    [EnsureCVar(Side.Server, typeof(StationGoalCVars), nameof(StationGoalCVars.MaxPlayers), 3)]
    public async Task OverridesReplaceDefaultModesAndRestrictStationCrew()
    {
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestStationGoalModeStation");
            Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 2, "Extended"), Is.False);
            Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 1, "Sandbox"), Is.False);
            Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 4, "Sandbox"), Is.False);
            Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 2, "Sandbox"), Is.True);
            Assert.That(goals.TryGetGoal(station, out _, out _, out var sent), Is.True);
            Assert.That(sent, Is.False);
        });
    }

    [Test]
    [EnsureCVar(Side.Server, typeof(StationGoalCVars), nameof(StationGoalCVars.Enabled), false)]
    public async Task DisabledAutomationStillAllowsManualOrders()
    {
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestStationGoalModeStation");
            Assert.That(goals.TryScheduleAutomaticGoal(station, "Bagel", 1, "Extended"), Is.False);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.TryGetGoal(station, out var id, out _, out var sent), Is.True);
            Assert.That(id, Is.EqualTo("StationGoalZoo"));
            Assert.That(sent, Is.True);
        });
    }
}
