#nullable enable
using Content.Client.Eui;
using Content.Client.Ghost.UI;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Medical;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using GhostSystem = Content.Server.Ghost.GhostSystem;

namespace Content.IntegrationTests.Tests.Medical;

[TestOf(typeof(SharedDefibrillatorSystem))]
public sealed class DefibrillatorMindTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    private static readonly ProtoId<DamageTypePrototype> Asphyxiation = "Asphyxiation";

    private async Task<EntityUid> PrepareShock()
    {
        await AddAtmosphere();
        await SpawnTarget("MobHuman");
        var defib = await PlaceInHands("Defibrillator");
        await RunSeconds((float) Comp<DefibrillatorComponent>(defib).ZapDelay.TotalSeconds);
        return ToServer(defib);
    }

    // The defibrillator itself heals enough asphyxiation damage to bring this patient below death.
    private async Task KillPatient(EntityUid patient, int extraDamage = 0)
    {
        var lethal = SEntMan.System<MobThresholdSystem>().GetThresholdForState(patient, MobState.Dead);
        var damage = new DamageSpecifier(ProtoMan.Index(Asphyxiation), lethal + extraDamage);
        await Server.WaitPost(() => SEntMan.System<DamageableSystem>().SetDamage(patient, damage));
        await RunTicks(3);
        Assert.That(SEntMan.GetComponent<MobStateComponent>(patient).CurrentState, Is.EqualTo(MobState.Dead));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task OnlyRevivedGhostIsInvitedToReturn(bool revivable)
    {
        await PrepareShock();
        var patient = STarget!.Value;
        var minds = SEntMan.System<SharedMindSystem>();
        var session = ServerSession!;
        var ui = Client.ResolveDependency<EuiManager>();
        Entity<MindComponent> mind = default;
        await Server.WaitPost(() =>
        {
            // The original actor still operates the pads. Use the connected client as the patient.
            mind = minds.CreateMind(session.UserId, "Patient");
            minds.TransferTo(mind.Owner, patient);
        });
        await KillPatient(patient, revivable ? 0 : 100);
        await Server.WaitPost(() =>
            SEntMan.System<GhostSystem>().SpawnGhost(mind.AsNullable(), patient, canReturn: true));
        await RunTicks(5);
        var ghost = mind.Comp!.VisitingEntity;
        Assert.That(ghost, Is.Not.Null);
        Assert.That(session.AttachedEntity, Is.EqualTo(ghost));
        Assert.That(ui.IsOpen<ReturnToBodyEui>(), Is.False);

        await Interact();

        if (!revivable)
        {
            Assert.That(Comp<MobStateComponent>().CurrentState, Is.EqualTo(MobState.Dead));
            Assert.That(ui.IsOpen<ReturnToBodyEui>(), Is.False);
            Assert.That(session.AttachedEntity, Is.EqualTo(ghost));
            return;
        }

        Assert.That(Comp<MobStateComponent>().CurrentState, Is.EqualTo(MobState.Critical));
        Assert.That(ui.IsOpen<ReturnToBodyEui>(), Is.True);
        Assert.That(session.AttachedEntity, Is.EqualTo(ghost), "Revival must leave the return decision to the ghost.");
        Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(patient));

        // Exercise the same return operation that the server runs when the ghost accepts.
        await Server.WaitPost(() => minds.UnVisit(session));
        await RunTicks(5);
        Assert.That(session.AttachedEntity, Is.EqualTo(patient));
        Assert.That(mind.Comp.VisitingEntity, Is.Null);
        await Server.WaitPost(() => minds.WipeMind(session));
    }

    public enum CancellationStage
    {
        DoAfter,
        User,
        Target,
    }

    [TestCase(CancellationStage.DoAfter)]
    [TestCase(CancellationStage.User)]
    [TestCase(CancellationStage.Target)]
    public async Task CancelledShockPreservesChargeAndReadiness(CancellationStage stage)
    {
        var defib = await PrepareShock();
        var patient = STarget!.Value;
        await KillPatient(patient);
        var battery = SEntMan.System<SharedBatterySystem>();
        var damage = SEntMan.System<DamageableSystem>();
        var system = SEntMan.System<SharedDefibrillatorSystem>();
        var before = damage.GetTotalDamage(patient);
        TestDefibInterceptionComponent? interceptor = null;
        await Server.WaitPost(() =>
        {
            // Isolate the per-use cost from passive drain during the wind-up.
            SEntMan.System<PowerCellSystem>().SetDrawEnabled(defib, false);
            if (stage != CancellationStage.DoAfter)
            {
                var source = stage == CancellationStage.User ? SPlayer : patient;
                interceptor = SEntMan.AddComponent<TestDefibInterceptionComponent>(source);
            }
        });
        var charge = battery.GetCharge(defib).Charge;
        await Interact(awaitDoAfters: false);
        if (interceptor == null)
            await CancelDoAfters();
        else
        {
            await AwaitDoAfters();
            Assert.That(interceptor.Invoked, Is.True);
        }

        Assert.That(Comp<MobStateComponent>().CurrentState, Is.EqualTo(MobState.Dead));
        Assert.That(damage.GetTotalDamage(patient), Is.EqualTo(before));
        Assert.That(battery.GetCharge(defib).Charge, Is.EqualTo(charge));
        await Server.WaitAssertion(() => Assert.That(system.CanZap(defib, patient, SPlayer), Is.True));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task RedirectOnlyRevivesFinalTarget(bool redirectOnUser)
    {
        await PrepareShock();
        var original = STarget!.Value;
        var replacement = ToServer(await Spawn("MobHuman"));
        await KillPatient(original);
        await KillPatient(replacement);
        var damage = SEntMan.System<DamageableSystem>();
        var before = damage.GetTotalDamage(original);
        await Server.WaitPost(() =>
        {
            var source = redirectOnUser ? SPlayer : original;
            SEntMan.AddComponent<TestDefibInterceptionComponent>(source).Redirect = replacement;
        });

        await Interact();

        Assert.That(Comp<MobStateComponent>().CurrentState, Is.EqualTo(MobState.Dead));
        Assert.That(damage.GetTotalDamage(original), Is.EqualTo(before));
        Assert.That(SEntMan.GetComponent<MobStateComponent>(replacement).CurrentState, Is.EqualTo(MobState.Critical));
    }
}

[RegisterComponent]
public sealed partial class TestDefibInterceptionComponent : Component
{
    public EntityUid? Redirect;
    public bool Invoked;
}

public sealed partial class TestDefibInterceptionSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<TestDefibInterceptionComponent, SelfBeforeDefibrillatorZapsEvent>(Intercept);
        SubscribeLocalEvent<TestDefibInterceptionComponent, TargetBeforeDefibrillatorZapsEvent>(Intercept);
    }

    private void Intercept(EntityUid uid, TestDefibInterceptionComponent component, BeforeDefibrillatorZapsEvent args)
    {
        component.Invoked = true;
        if (component.Redirect is { } target)
            args.DefibTarget = target;
        else
            args.Cancel();
    }
}
