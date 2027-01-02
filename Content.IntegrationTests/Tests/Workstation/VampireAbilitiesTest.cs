#nullable enable
using Content.Server.Workstation.Vampire;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireAbilitiesTest : VampireTestBase
{
    private static readonly ProtoId<DamageTypePrototype> Heat = "Heat";

    [Test]
    public async Task HypnosisStunsForFourSecondsAndSharesCooldownAcrossTargets()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var target = Person();
            var other = Person();
            var vampire = SComp<VampireComponent>(actor);
            vampire.Total = 40;
            vampire.Blood = 19;
            Assert.That(Vamp.Complete(actor, target, VampireRite.Hypnotize), Is.False);
            Assert.That(SEntMan.HasComponent<StunnedComponent>(target), Is.False);
            Assert.That(vampire.Blood, Is.EqualTo(19));

            vampire.Blood = 40;
            Assert.That(Vamp.Complete(actor, target, VampireRite.Hypnotize), Is.True);
            Assert.That(SEntMan.HasComponent<StunnedComponent>(target), Is.True);
            var effects = Server.System<StatusEffectsSystem>();
            Assert.That(effects.TryGetTime(target, SharedStunSystem.StunId, out var stun), Is.True);
            Assert.That(stun.EndEffectTime, Is.EqualTo(SGameTiming.CurTime + TimeSpan.FromSeconds(4)));
            Assert.That(vampire.NextHypnosis, Is.EqualTo(SGameTiming.CurTime + TimeSpan.FromSeconds(30)));

            // Another target is eligible and enough blood remains, but the actor is on cooldown.
            Assert.That(Vamp.Complete(actor, other, VampireRite.Hypnotize), Is.False);
            Assert.That(SEntMan.HasComponent<StunnedComponent>(other), Is.False);
            Assert.That(vampire.Blood, Is.EqualTo(20));
            Assert.That(vampire.Total, Is.EqualTo(40));
        });
    }

    [Test]
    public async Task RejuvenationSpendsBloodOnlyWhenHealingAndPreservesObjectiveProgress()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            vampire.Total = vampire.Blood = 40;
            Assert.That(Vamp.Complete(actor, actor, VampireRite.Rejuvenate), Is.False);
            Assert.That(vampire.Blood, Is.EqualTo(40));

            var damage = Server.System<DamageableSystem>();
            var body = SComp<DamageableComponent>(actor);
            damage.TryChangeDamage(actor, new DamageSpecifier(SProtoMan.Index(Heat), 30), true);
            var before = damage.GetPositiveDamage((actor, body)).GetTotal();
            Assert.That(Vamp.Complete(actor, actor, VampireRite.Rejuvenate), Is.True);
            Assert.That(vampire.NextHeal, Is.EqualTo(SGameTiming.CurTime + TimeSpan.FromSeconds(30)));
            Assert.That(Vamp.Complete(actor, actor, VampireRite.Rejuvenate), Is.False);
            Assert.That(damage.GetPositiveDamage((actor, body)).GetTotal(), Is.EqualTo(before - 20));
            Assert.That(vampire.Blood, Is.EqualTo(20));
            Assert.That(vampire.Total, Is.EqualTo(40));
        });
    }
}
