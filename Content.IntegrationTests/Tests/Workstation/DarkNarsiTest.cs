#nullable enable
using Content.Server.Mind;
using Content.Server.Workstation.DarkForces;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkNarsiTest : DarkForcesTestBase
{
    private static readonly ProtoId<DamageTypePrototype> Heat = "Heat";

    private void KillVictim(EntityUid victim)
    {
        var injury = new DamageSpecifier(SProtoMan.Index(Heat), 230);
        Server.System<DamageableSystem>().TryChangeDamage(victim, injury, true);
        Assert.That(Server.System<MobStateSystem>().IsDead(victim), Is.True);
    }

    [Test]
    public async Task LosingPartnerInterruptsFinalRiteWithoutConsumingOfferings()
    {
        await CreateTestMap();
        EntityUid partner = default, rule = default;
        await Server.WaitAssertion(() =>
        {
            rule = StartDark(DarkForcesMode.Narsi);
            var actor = Person(true);
            SEntMan.EnsureComponent<GodmodeComponent>(actor);
            partner = Person(true);
            var altar = Deploy(actor);
            for (var i = 0; i < 2; i++)
            {
                var victim = Person();
                KillVictim(victim);
                Assert.That(Dark.Complete(actor, victim, DarkRite.Contribute), Is.True);
            }
            Assert.That(Dark.Begin(actor, altar, DarkRite.Finish), Is.True);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var state = SComp<DarkForcesRuleComponent>(rule);
            Assert.That(Server.System<Content.Shared.DoAfter.SharedDoAfterSystem>().IsRunning(state.SharedRite), Is.True);
            KillVictim(partner);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var state = SComp<DarkForcesRuleComponent>(rule);
            Assert.That(Server.System<Content.Shared.DoAfter.SharedDoAfterSystem>().IsRunning(state.SharedRite), Is.False);
            Assert.That(state.Won, Is.False);
            Assert.That(state.Targets, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task TwoDistinctOfferingsNeedTwoLivingCultistsToFinish()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var rule = SComp<DarkForcesRuleComponent>(StartDark(DarkForcesMode.Narsi));
            var actor = Person(true);
            var altar = Deploy(actor);
            var first = Person();
            var second = Person();
            Assert.That(Dark.Complete(actor, first, DarkRite.Contribute), Is.False);

            var unplayed = SSpawnAtPosition("MobHuman", TestMap!.GridCoords);
            KillVictim(unplayed);
            Assert.That(Dark.Complete(actor, unplayed, DarkRite.Contribute), Is.False);
            Assert.That(rule.Targets, Is.Empty);

            KillVictim(first);
            Assert.That(Dark.Complete(actor, first, DarkRite.Contribute), Is.True);
            Assert.That(Dark.Complete(actor, first, DarkRite.Contribute), Is.False);
            Assert.That(rule.Targets.Count, Is.EqualTo(1));

            var minds = Server.System<MindSystem>();
            Assert.That(minds.TryGetMind(second, out var mind, out _), Is.True);
            KillVictim(second);
            minds.WipeMind(mind);
            Assert.That(minds.TryGetMind(second, out _, out _), Is.False);
            Assert.That(Dark.Complete(actor, second, DarkRite.Contribute), Is.True);
            Assert.That(rule.Targets.Count, Is.EqualTo(2));
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.False);
            Assert.That(rule.Won, Is.False);

            Person(true);
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.True);
            Assert.That(rule.Won, Is.True);
        });
    }

    [Test]
    public async Task OfferingHealsOnlyTheOfficiantAndPreservesBody()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            StartDark(DarkForcesMode.Narsi);
            var actor = Person(true);
            Deploy(actor);
            var victim = Person();
            KillVictim(victim);
            var damage = Server.System<DamageableSystem>();
            var before = damage.GetPositiveDamage((victim, SComp<DamageableComponent>(victim)));
            damage.TryChangeDamage(actor, new DamageSpecifier(SProtoMan.Index(Heat), 30), true);
            var initial = damage.GetPositiveDamage((actor, SComp<DamageableComponent>(actor))).GetTotal();

            Assert.That(Dark.Complete(actor, victim, DarkRite.Contribute), Is.True);
            Assert.That(Server.System<MobStateSystem>().IsDead(victim), Is.True);
            Assert.That(damage.GetPositiveDamage((victim, SComp<DamageableComponent>(victim))), Is.EqualTo(before));
            Assert.That(damage.GetPositiveDamage((actor, SComp<DamageableComponent>(actor))).GetTotal(),
                Is.EqualTo(initial - 15));
        });
    }
}
