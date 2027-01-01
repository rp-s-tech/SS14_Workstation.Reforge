#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Server.Voting;
using Content.Server.Voting.Managers;
using Content.Server.Workstation.StationGoals;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Voting;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Station;

public sealed class StationGoalPresetVoteTest : GameTest
{
    // Both rounds run the same rules. Only the public preset should affect orders.
    [TestPrototypes]
    private const string Weights = """
        - type: weightedRandom
          id: TestStationGoalSecret
          weights:
            Greenshift: 1
        """;

    public override PoolSettings PoolSettings => new()
    {
        Dirty = true,
        InLobby = true,
        Map = PoolManager.TestStation,
    };

    [SidedDependency(Side.Server)] private ServerGameTicker _ticker = default!;
    [SidedDependency(Side.Server)] private IVoteManager _votes = default!;
    [SidedDependency(Side.Server)] private StationGoalSystem _goals = default!;

    [TestCase(false)]
    [TestCase(true)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.VoteTimerPreset), 0)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.SecretWeightPrototype), "TestStationGoalSecret")]
    [EnsureCVar(Side.Server, typeof(StationGoalCVars), nameof(StationGoalCVars.AllowedPresets), "Greenshift")]
    public async Task PresetVoteOnlyAffectsNextRound(bool cancel)
    {
        await Server.WaitPost(() => _ticker.SetGamePreset("Greenshift"));
        await StartCrewedRound();

        EntityUid previous = default;
        IVoteHandle vote = default!;
        string? original = null;
        await Server.WaitAssertion(() =>
        {
            previous = CrewedStation();
            Assert.That(_goals.TryGetGoal(previous, out original, out _, out var sent), Is.True);
            Assert.That(sent, Is.False);

            // Cast before the next vote manager update so no wall-clock wait is needed.
            _votes.CreateStandardVote(null, StandardVoteType.Preset);
            vote = _votes.ActiveVotes.Single();
            var option = vote.VotesPerOption.Keys.ToList().IndexOf("Secret");
            Assert.That(option, Is.GreaterThanOrEqualTo(0));
            vote.CastVote(ServerSession!, option);
            Assert.That(vote.VotesPerOption["Secret"], Is.EqualTo(1));
            if (cancel)
                vote.Cancel();
        });

        await RunTicksSync(3);
        var next = cancel ? "Greenshift" : "Secret";
        await Server.WaitAssertion(() =>
        {
            Assert.That(vote.Finished, Is.True);
            Assert.That(vote.Cancelled, Is.EqualTo(cancel));
            Assert.That(_ticker.Preset?.ID, Is.EqualTo(next));
            Assert.That(_ticker.CurrentPreset?.ID, Is.EqualTo("Greenshift"));
            Assert.That(_goals.TryGetGoal(previous, out var current, out _, out var sent), Is.True);
            Assert.That(current, Is.EqualTo(original));
            Assert.That(sent, Is.False);

            // Exercise cleanup of issued documents as well as a pending delivery.
            if (cancel)
            {
                _goals.UpdateScheduledGoals(SGameTiming.CurTime + TimeSpan.FromMinutes(3));
                Assert.That(_goals.GetHistory(previous), Is.Not.Empty);
            }
        });

        await Pair.WaitCommand("golobby");
        await Pair.RunUntilSynced();
        await Server.WaitAssertion(() =>
        {
            Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));
            Assert.That(_goals.TryGetGoal(previous, out _, out _, out _), Is.False);
            Assert.That(_goals.GetHistory(previous), Is.Empty);
        });

        await StartCrewedRound();
        await Server.WaitAssertion(() =>
        {
            Assert.That(_ticker.CurrentPreset?.ID, Is.EqualTo(next));
            var station = CrewedStation();
            Assert.That(_goals.GetHistory(station), Is.Empty);
            Assert.That(_goals.TryGetGoal(station, out _, out _, out var sent), Is.EqualTo(cancel));
            Assert.That(sent, Is.False);
            _goals.UpdateScheduledGoals(SGameTiming.CurTime + TimeSpan.FromMinutes(3));
            Assert.That(_goals.GetCurrentOrderId(station) > 0, Is.EqualTo(cancel));
            Assert.That(_goals.GetHistory(previous), Is.Empty);
        });
    }

    private async Task StartCrewedRound()
    {
        await Pair.WaitClientCommand("toggleready True");
        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();
    }

    private EntityUid CrewedStation()
    {
        Assert.That(_ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
        var station = Server.System<ServerStationSystem>().GetOwningStation(ServerSession!.AttachedEntity);
        Assert.That(station, Is.Not.Null);
        Assert.That(_goals.IsEligibleStation(station!.Value), Is.True);
        return station.Value;
    }
}
