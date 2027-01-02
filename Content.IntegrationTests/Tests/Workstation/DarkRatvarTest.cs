#nullable enable
using Content.Server.Power.EntitySystems;
using Content.Server.Workstation.DarkForces;
using Content.Shared.Power.Components;
using Content.Shared.Workstation.DarkForces;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkRatvarTest : DarkForcesTestBase
{
    [Test]
    public async Task DisabledOrDepletedApcCannotContribute()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var rule = SComp<DarkForcesRuleComponent>(StartDark(DarkForcesMode.Ratvar));
            var actor = Person(true);
            Deploy(actor);
            var apc = SSpawnAtPosition("APCBasic", TestMap!.GridCoords);
            var battery = SComp<BatteryComponent>(apc);
            var batteries = Server.System<BatterySystem>();
            var breakers = Server.System<ApcSystem>();

            breakers.ApcToggleBreaker(apc);
            var initial = batteries.GetCharge(apc).Charge;
            Assert.That(initial, Is.GreaterThan(500f));
            Assert.That(Dark.Complete(actor, apc, DarkRite.Contribute), Is.False);
            Assert.That(batteries.GetCharge(apc).Charge, Is.EqualTo(initial));

            breakers.ApcToggleBreaker(apc);
            batteries.SetCharge((apc, battery), 499f);
            Assert.That(Dark.Complete(actor, apc, DarkRite.Contribute), Is.False);
            Assert.That(batteries.GetCharge(apc).Charge, Is.EqualTo(499f));
            Assert.That(rule.Targets, Is.Empty);

            batteries.SetCharge((apc, battery), 500f);
            Assert.That(Dark.Complete(actor, apc, DarkRite.Contribute), Is.True);
            Assert.That(batteries.GetCharge(apc).Charge, Is.Zero);
            Assert.That(rule.Targets, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task ThreeDistinctApcsAndTwoWorshippersAreRequired()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var rule = SComp<DarkForcesRuleComponent>(StartDark(DarkForcesMode.Ratvar));
            var actor = Person(true);
            var altar = Deploy(actor);
            var batteries = Server.System<BatterySystem>();

            // Stay in a single simulation tick to exclude charging by the power network.
            for (var i = 0; i < 3; i++)
            {
                var apc = SSpawnAtPosition("APCBasic", TestMap!.GridCoords);
                var initial = batteries.GetCharge(apc).Charge;
                Assert.That(Dark.CanPerform(actor, apc, DarkRite.Contribute), Is.True);
                Assert.That(batteries.GetCharge(apc).Charge, Is.EqualTo(initial));
                Assert.That(Dark.Complete(actor, apc, DarkRite.Contribute), Is.True);
                Assert.That(Dark.Complete(actor, apc, DarkRite.Contribute), Is.False);
                Assert.That(batteries.GetCharge(apc).Charge, Is.EqualTo(initial - 500f));
                Assert.That(rule.Targets, Has.Count.EqualTo(i + 1));
            }

            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.False);
            Assert.That(rule.Won, Is.False);
            Person(true);
            Assert.That(Dark.Complete(actor, altar, DarkRite.Finish), Is.True);
            Assert.That(rule.Won, Is.True);
        });
    }
}
