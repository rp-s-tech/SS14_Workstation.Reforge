#nullable enable
using Content.Server.Workstation.Vampire;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireVictoryTest : VampireTestBase
{
    private static readonly ProtoId<DamageTypePrototype> Heat = "Heat";

    [Test]
    public async Task VictoryRequiresBothLifetimeBloodAndDistinctVictims()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            var target = Person();
            vampire.Victims.Add(target);
            vampire.Victims.Add(Person());
            vampire.Total = 100;
            vampire.Blood = 40;
            Assert.That(Vamp.Complete(actor, target, VampireRite.Bind), Is.True);
            Assert.That(vampire.Blood, Is.Zero);
            Assert.That(Vamp.HasWon(actor), Is.False, "Two victims are not enough.");

            vampire.Victims.Add(Person());
            vampire.Total = 99;
            Assert.That(Vamp.HasWon(actor), Is.False, "Three victims still require 100 blood.");
            vampire.Total = 100;
            Assert.That(Vamp.HasWon(actor), Is.True, "Spending stored blood must not undo progress.");
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task VictoryRequiresBothVampireAndThrallToSurvive(bool killVampire)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var target = Person();
            Assert.That(Vamp.Complete(actor, target, VampireRite.Feed), Is.True);
            for (var i = 0; i < 4; i++)
                Assert.That(Vamp.Complete(actor, Person(), VampireRite.Feed), Is.True);

            Assert.That(Vamp.HasWon(actor), Is.False, "Feeding alone cannot win the round.");
            Assert.That(Vamp.Complete(actor, target, VampireRite.Bind), Is.True);
            Assert.That(Vamp.HasWon(actor), Is.True);

            var victim = killVampire ? actor : target;
            var lethal = new DamageSpecifier(SProtoMan.Index(Heat), 230);
            Server.System<DamageableSystem>().TryChangeDamage(victim, lethal, true);
            Assert.That(Server.System<MobStateSystem>().IsDead(victim), Is.True);
            Assert.That(Vamp.HasWon(actor), Is.False);
        });
    }
}
