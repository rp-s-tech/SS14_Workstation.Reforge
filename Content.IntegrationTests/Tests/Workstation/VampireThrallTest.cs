#nullable enable
using Content.Server.Roles;
using Content.Server.Workstation.Vampire;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireThrallTest : VampireTestBase
{
    private static readonly ProtoId<DamageTypePrototype> Heat = "Heat";

    [Test]
    public async Task BindingNeedsAPreviousBiteAndDoesNotReplaceAnExistingThrall()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            var vampire = SComp<VampireComponent>(actor);
            var first = Person();
            var second = Person();
            Assert.That(Vamp.Complete(actor, first, VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, first, VampireRite.Bind), Is.False);
            Assert.That(Vamp.Complete(actor, second, VampireRite.Feed), Is.True);
            Assert.That(vampire.Blood, Is.EqualTo(40));

            var untouched = Person();
            Assert.That(Vamp.Complete(actor, untouched, VampireRite.Bind), Is.False);
            Assert.That(vampire.Thrall, Is.Null);
            Assert.That(vampire.Blood, Is.EqualTo(40));
            Assert.That(Vamp.Complete(actor, first, VampireRite.Bind), Is.True);
            Assert.That(vampire.Blood, Is.Zero);
            Assert.That(vampire.Total, Is.EqualTo(40));
            Assert.That(SComp<VampireThrallComponent>(first).Master, Is.EqualTo(actor));

            // Both the previous bite and the cost must be satisfied for the second
            // target, so the existing bond is the only reason to refuse it.
            Assert.That(Vamp.Complete(actor, untouched, VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, Person(), VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, second, VampireRite.Bind), Is.False);
            Assert.That(vampire.Blood, Is.EqualTo(40));
            Assert.That(vampire.Thrall, Is.EqualTo(first));
            Assert.That(SEntMan.HasComponent<VampireThrallComponent>(second), Is.False);
        });
    }

    [Test]
    public async Task DeathOfMasterReleasesBodyAndMind()
    {
        await CreateTestMap();
        EntityUid target = default, mind = default;
        await Server.WaitAssertion(() =>
        {
            var actor = StartVampire();
            target = Person();
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(target, out mind, out _), Is.True);
            Assert.That(Vamp.Complete(actor, target, VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, Person(), VampireRite.Feed), Is.True);
            Assert.That(Vamp.Complete(actor, target, VampireRite.Bind), Is.True);
            Assert.That(Server.System<SharedRoleSystem>().MindIsAntagonist(mind), Is.True);
            var status = Server.ResolveDependency<ILocalizationManager>().GetString("ws-thrall-status", ("master", actor));
            Assert.That(Server.System<RoleSystem>().MindGetBriefing(mind), Does.Contain(status));

            var lethal = new DamageSpecifier(SProtoMan.Index(Heat), 230);
            Server.System<DamageableSystem>().TryChangeDamage(actor, lethal, true);
            Assert.That(Server.System<MobStateSystem>().IsDead(actor), Is.True);
        });

        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.HasComponent<VampireThrallComponent>(target), Is.False);
            Assert.That(Server.System<SharedMindSystem>().TryGetMind(target, out var current, out _), Is.True);
            Assert.That(current, Is.EqualTo(mind));
            Assert.That(Server.System<SharedRoleSystem>().MindIsAntagonist(current), Is.False);
            Assert.That(Server.System<RoleSystem>().MindGetBriefing(current), Is.Null.Or.Empty);
        });
    }
}
