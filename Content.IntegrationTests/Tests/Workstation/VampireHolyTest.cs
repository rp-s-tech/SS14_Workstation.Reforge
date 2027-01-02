#nullable enable
using Content.Server.Workstation.Vampire;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Mind;
using Content.Shared.Roles;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireHolyTest : VampireTestBase
{
    private EntityUid MindOf(EntityUid person)
    {
        Assert.That(Server.System<SharedMindSystem>().TryGetMind(person, out var mind, out _), Is.True);
        return mind;
    }

    private EntityUid Chaplain()
    {
        var priest = Person();
        Server.System<SharedRoleSystem>().MindAddJobRole(MindOf(priest), silent: true, jobPrototype: "Chaplain");
        return priest;
    }

    private void InjectHolyWater(EntityUid person)
    {
        var solutions = Server.System<SharedSolutionContainerSystem>();
        var stream = SComp<BloodstreamComponent>(person);
        Assert.That(solutions.TryGetSolution(person, stream.MetabolitesSolutionName, out var metabolites), Is.True);
        Assert.That(solutions.TryAddReagent(metabolites!.Value, "Holywater", 10), Is.True);
    }

    [Test]
    public async Task ChaplainAndHolyWaterProtectAgainstFeedingAndHypnosis()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            vampire.Blood = 40;
            var priest = Chaplain();
            var patient = Person();
            Assert.That(Vamp.CanPerform(actor, patient, VampireRite.Feed), Is.True);
            Assert.That(Vamp.CanPerform(actor, patient, VampireRite.Hypnotize), Is.True);
            InjectHolyWater(patient);

            foreach (var target in new[] { priest, patient })
            {
                Assert.That(Vamp.Complete(actor, target, VampireRite.Feed), Is.False);
                Assert.That(Vamp.Complete(actor, target, VampireRite.Hypnotize), Is.False);
            }

            Assert.That(vampire.Blood, Is.EqualTo(40));
            Assert.That(vampire.Victims, Is.Empty);
        });
    }

    [Test]
    public async Task OnlyChaplainCanReleaseThrallAndRemoveItsMindRole()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var target = Person();
            var mind = MindOf(target);
            var roles = Server.System<SharedRoleSystem>();
            var vampire = SComp<VampireComponent>(actor);
            vampire.Blood = 40;
            Assert.That(Vamp.Complete(actor, target, VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, target, VampireRite.Bind), Is.True);
            Assert.That(roles.MindIsAntagonist(mind), Is.True);
            Assert.That(Vamp.Complete(Person(), target, VampireRite.Cleanse), Is.False);
            Assert.That(vampire.Thrall, Is.EqualTo(target));

            var priest = Chaplain();
            Assert.That(Vamp.Complete(priest, target, VampireRite.Cleanse), Is.True);
            Assert.That(vampire.Thrall, Is.Null);
            Assert.That(SEntMan.HasComponent<VampireThrallComponent>(target), Is.False);
            Assert.That(roles.MindIsAntagonist(mind), Is.False);
            Assert.That(roles.MindIsAntagonist(MindOf(priest)), Is.False);
            Assert.That(Vamp.Complete(priest, target, VampireRite.Cleanse), Is.False);
        });
    }

    [Test]
    public async Task HolyWaterDrainsReserveOnceWithoutReducingLifetimeTotal()
    {
        await CreateTestMap();
        EntityUid actor = default;
        await Server.WaitAssertion(() =>
        {
            actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            vampire.Blood = 40;
            vampire.Total = 60;
            InjectHolyWater(actor);
        });

        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            var vampire = SComp<VampireComponent>(actor);
            Assert.That(vampire.Blood, Is.EqualTo(30));
            Assert.That(vampire.Total, Is.EqualTo(60));
        });
    }
}
