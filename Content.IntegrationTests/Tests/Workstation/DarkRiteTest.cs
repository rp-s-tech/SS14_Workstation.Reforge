#nullable enable
using Content.Server.Workstation.DarkForces;
using Content.Shared.Damage.Components;
using Content.Shared.DoAfter;
using Content.Shared.Mind;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkRiteTest : DarkForcesTestBase
{
    private EntityUid BeginDeployment()
    {
        var actor = Person(true);
        // The small test grid is in vacuum. Only the test should interrupt the rite.
        SEntMan.EnsureComponent<GodmodeComponent>(actor);
        Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.True);
        return actor;
    }

    [Test]
    public async Task DeploymentRequiresFourSecondsAndRejectsDuplicate()
    {
        await CreateTestMap();
        EntityUid actor = default, rule = default;
        await Server.WaitAssertion(() =>
        {
            rule = StartDark(DarkForcesMode.Pontific);
            actor = BeginDeployment();
            Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.False);
        });

        await RunSeconds(3);
        await Server.WaitAssertion(() =>
        {
            var state = SComp<DarkForcesRuleComponent>(rule);
            Assert.That(state.Altar, Is.Null);
            Assert.That(Server.System<SharedDoAfterSystem>().IsRunning(state.SharedRite), Is.True);
        });

        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            var altar = SComp<DarkForcesRuleComponent>(rule).Altar;
            Assert.That(altar, Is.Not.Null);
            Assert.That(SComp<TransformComponent>(altar!.Value).Anchored, Is.True);
            Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.False);
        });
    }

    [Test]
    public async Task CancelledDeploymentReleasesSharedRite()
    {
        await CreateTestMap();
        EntityUid actor = default, rule = default;
        await Server.WaitAssertion(() =>
        {
            rule = StartDark(DarkForcesMode.Pontific);
            actor = BeginDeployment();
        });

        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var pending = SComp<DarkForcesRuleComponent>(rule).SharedRite;
            var actions = Server.System<SharedDoAfterSystem>();
            Assert.That(actions.IsRunning(pending), Is.True);
            actions.Cancel(pending);
        });

        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<DarkForcesRuleComponent>(rule).Altar, Is.Null);
            Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.True);
        });
        await RunSeconds(5);
        await Server.WaitAssertion(() => Assert.That(SComp<DarkForcesRuleComponent>(rule).Altar, Is.Not.Null));
    }

    [Test]
    public async Task NewMindCannotInheritPendingRiteOrInitiateAnother()
    {
        await CreateTestMap();
        EntityUid actor = default, rule = default;
        await Server.WaitAssertion(() =>
        {
            rule = StartDark(DarkForcesMode.Pontific);
            actor = BeginDeployment();
        });

        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            var minds = Server.System<SharedMindSystem>();
            Assert.That(minds.TryGetMind(actor, out var original, out _), Is.True);
            minds.WipeMind(original);
            var replacement = minds.CreateMind(null);
            minds.TransferTo(replacement.Owner, actor, mind: replacement);
        });

        await RunSeconds(4);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SComp<DarkForcesRuleComponent>(rule).Altar, Is.Null);
            Assert.That(Dark.Begin(actor, actor, DarkRite.Deploy), Is.False);
        });
    }
}
