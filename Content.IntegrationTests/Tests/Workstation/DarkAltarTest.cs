#nullable enable
using Content.Server.Workstation.DarkForces;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkAltarTest : DarkForcesTestBase
{
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    [Test]
    public async Task CrewCanDestroyAltarAndResetProgressButCannotPerformRites()
    {
        await CreateTestMap();
        EntityUid ruleId = default;
        EntityUid actor = default;
        EntityUid altar = default;
        await Server.WaitAssertion(() =>
        {
            ruleId = StartDark(DarkForcesMode.Pontific);
            actor = Person(true);
            var crew = Person();
            Assert.That(Dark.Begin(crew, crew, DarkRite.Deploy), Is.False);
            altar = Deploy(actor);
            Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.False);

            var victim = Person();
            Assert.That(Dark.Begin(crew, victim, DarkRite.Contribute), Is.False);
            Assert.That(Dark.Complete(actor, victim, DarkRite.Contribute), Is.True);
            Assert.That(SComp<DarkForcesRuleComponent>(ruleId).Targets.Count, Is.EqualTo(1));

            var damage = new DamageSpecifier(SProtoMan.Index(Blunt), 100);
            Assert.That(Server.System<DamageableSystem>().TryChangeDamage(altar, damage, origin: crew), Is.True);
        });

        // Destructible queues deletion until the end of the tick.
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.Deleted(altar), Is.True);
            var rule = SComp<DarkForcesRuleComponent>(ruleId);
            Assert.That(rule.Altar, Is.Null);
            Assert.That(rule.Targets, Is.Empty);
            Assert.That(rule.Won, Is.False);

            var replacement = Deploy(actor);
            Assert.That(replacement, Is.Not.EqualTo(altar));
            Assert.That(Dark.Complete(actor, Person(), DarkRite.Contribute), Is.True);
            Assert.That(rule.Targets.Count, Is.EqualTo(1));
            Assert.That(Dark.Begin(actor, replacement, DarkRite.Finish), Is.False);
        });
    }
}
