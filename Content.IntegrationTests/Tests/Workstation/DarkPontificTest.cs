#nullable enable
using Content.Server.Workstation.DarkForces;
using Content.Shared.StatusEffectNew;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkPontificTest : DarkForcesTestBase
{
    private static readonly EntProtoId Mark = "WorkstationPontificMark";

    [Test]
    public async Task PontificNeedsTwoDistinctVictimsAndMustFinishAtAltar()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var ruleId = StartDark(DarkForcesMode.Pontific);
            var rule = SEntMan.GetComponent<DarkForcesRuleComponent>(ruleId);
            var actor = Person(true);
            var altar = Deploy(actor);
            var first = Person();
            var second = Person();
            var effects = Server.System<StatusEffectsSystem>();

            Assert.That(Dark.Complete(actor, actor, DarkRite.Contribute), Is.False);
            Assert.That(effects.HasStatusEffect(actor, Mark), Is.False);
            Assert.That(rule.Targets, Is.Empty);

            Assert.That(Dark.Complete(actor, first, DarkRite.Contribute), Is.True);
            Assert.That(effects.HasStatusEffect(first, Mark), Is.True);
            Assert.That(Dark.Complete(actor, first, DarkRite.Contribute), Is.False);
            Assert.That(rule.Targets, Has.Count.EqualTo(1));
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.False);

            Assert.That(Dark.Complete(actor, second, DarkRite.Contribute), Is.True);
            Assert.That(effects.HasStatusEffect(second, Mark), Is.True);
            Assert.That(rule.Targets, Has.Count.EqualTo(2));
            Assert.That(rule.Won, Is.False);
            Assert.That(Dark.Complete(actor, second, DarkRite.Finish), Is.False);
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.True);
            Assert.That(rule.Won, Is.True);
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.False);
        });
    }
}
