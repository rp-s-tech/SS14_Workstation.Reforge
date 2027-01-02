#nullable enable
using System;
using Content.Server.Workstation.Vampire;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireFeedingTest : VampireTestBase
{
    [Test]
    public async Task CooldownBelongsToVictimAndRepeatBitesCountOnce()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            var first = Person();
            var second = Person();
            var before = Blood(first);
            var now = SGameTiming.CurTime;

            Assert.That(Vamp.Complete(actor, first, VampireRite.Feed), Is.True);
            Assert.That(Blood(first), Is.EqualTo(before - 20));
            Assert.That(vampire.Blood, Is.EqualTo(20));
            Assert.That(vampire.Total, Is.EqualTo(20));
            var bite = SComp<VampireBiteComponent>(first);
            Assert.That(bite.NextBite, Is.EqualTo(now + TimeSpan.FromSeconds(60)));

            Assert.That(Vamp.Complete(actor, first, VampireRite.Feed), Is.False);
            Assert.That(Blood(first), Is.EqualTo(before - 20));
            Assert.That(Vamp.Complete(actor, second, VampireRite.Feed), Is.True);

            // Exercise the expiry boundary without ticking blood regeneration.
            bite.NextBite = now;
            Assert.That(Vamp.Complete(actor, first, VampireRite.Feed), Is.True);
            Assert.That(Blood(first), Is.EqualTo(before - 40));
            Assert.That(vampire.Blood, Is.EqualTo(60));
            Assert.That(vampire.Total, Is.EqualTo(60));
            Assert.That(vampire.Victims, Is.EquivalentTo(new[] { first, second }));
        });
    }

    [TestCase(19, false)]
    [TestCase(20, true)]
    public async Task FeedingPreservesHalfTheBloodSupply(int spare, bool allowed)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            var target = Person();
            var stream = SComp<BloodstreamComponent>(target);
            var full = Blood(target);
            var half = full * 0.5f;
            var start = half + spare;
            var bloodstream = Server.System<BloodstreamSystem>();
            Assert.That(bloodstream.TryModifyBloodLevel((target, stream), start - full), Is.True);
            Assert.That(Blood(target), Is.EqualTo(start));

            Assert.That(Vamp.Complete(actor, target, VampireRite.Feed), Is.EqualTo(allowed));
            Assert.That(Blood(target), Is.EqualTo(allowed ? half : start));
            Assert.That(vampire.Blood, Is.EqualTo(allowed ? 20 : 0));
            Assert.That(vampire.Total, Is.EqualTo(allowed ? 20 : 0));
            Assert.That(vampire.Victims.Contains(target), Is.EqualTo(allowed));
            Assert.That(SEntMan.HasComponent<VampireBiteComponent>(target), Is.EqualTo(allowed));
        });
    }

    private FixedPoint2 Blood(EntityUid target)
    {
        var solutions = Server.System<SharedSolutionContainerSystem>();
        var name = SComp<BloodstreamComponent>(target).BloodSolutionName;
        Assert.That(solutions.TryGetSolution(target, name, out _, out var solution), Is.True);
        return solution!.Volume;
    }
}
