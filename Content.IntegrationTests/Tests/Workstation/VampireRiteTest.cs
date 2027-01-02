#nullable enable
using System.Numerics;
using Content.Server.Workstation.Vampire;
using Content.Shared.Damage.Components;
using Content.Shared.Mind;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireRiteTest : VampireTestBase
{
    private (EntityUid Actor, EntityUid Target) BeginFeeding()
    {
        var actor = StartVampire();
        var target = Person();
        // Avoid interruptions from vacuum damage and from overlapping bodies pushing apart.
        SEntMan.EnsureComponent<GodmodeComponent>(actor);
        SEntMan.EnsureComponent<GodmodeComponent>(target);
        var transforms = Server.System<SharedTransformSystem>();
        transforms.SetLocalPosition(actor, new Vector2(0.1f, 0.1f));
        transforms.SetLocalPosition(target, new Vector2(0.9f, 0.9f));
        Assert.That(Vamp.Begin(actor, target, VampireRite.Feed), Is.True);
        return (actor, target);
    }

    [Test]
    public async Task FeedingTakesFiveSecondsAndRejectsDuplicateInput()
    {
        await CreateTestMap();
        EntityUid actor = default, target = default;
        await Server.WaitAssertion(() =>
        {
            (actor, target) = BeginFeeding();
            Assert.That(Vamp.Begin(actor, target, VampireRite.Feed), Is.False);
        });

        await RunSeconds(4.5f);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<VampireComponent>(actor).Total, Is.Zero);
            Assert.That(SEntMan.HasComponent<VampireBiteComponent>(target), Is.False);
        });

        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var vampire = SComp<VampireComponent>(actor);
            Assert.That(vampire.Total, Is.EqualTo(20));
            Assert.That(vampire.Blood, Is.EqualTo(20));
            Assert.That(vampire.Victims, Does.Contain(target));
            Assert.That(SEntMan.HasComponent<VampireBiteComponent>(target), Is.True);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ReplacingEitherMindInterruptsFeeding(bool replaceActor)
    {
        await CreateTestMap();
        EntityUid actor = default, target = default;
        await Server.WaitAssertion(() =>
        {
            (actor, target) = BeginFeeding();
        });

        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var body = replaceActor ? actor : target;
            var minds = Server.System<SharedMindSystem>();
            Assert.That(minds.TryGetMind(body, out var original, out _), Is.True);
            minds.WipeMind(original);
            var replacement = minds.CreateMind(null);
            minds.TransferTo(replacement.Owner, body, mind: replacement);
        });

        await RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<VampireBiteComponent>(target), Is.False);
            if (replaceActor)
                Assert.That(Vamp.Begin(actor, target, VampireRite.Feed), Is.False);
            else
                Assert.That(SComp<VampireComponent>(actor).Total, Is.Zero);
        });
    }
}
