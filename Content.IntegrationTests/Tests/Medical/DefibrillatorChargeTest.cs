#nullable enable
using Content.IntegrationTests.Tests.Helpers;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Medical;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.PowerCell;
using Content.Shared.PowerCell.Components;
using Content.Shared.Timing.Systems;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Medical;

[TestOf(typeof(SharedDefibrillatorSystem))]
public sealed class DefibrillatorChargeTest : InteractionTest
{
    private sealed class ZapListenerSystem : TestListenerSystem<TargetDefibrillatedEvent>;

    protected override string PlayerPrototype => "MobHuman";

    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    // A null shot count means a full cell. A fractional remainder cannot power another shock.
    [TestCase(MobState.Alive, null)]
    [TestCase(MobState.Dead, null)]
    [TestCase(MobState.Alive, 1f)]
    [TestCase(MobState.Dead, 1f)]
    [TestCase(MobState.Dead, 1.5f)]
    public async Task CompletedShockConsumesOneCharge(MobState initialState, float? shots)
    {
        await AddAtmosphere();
        await SpawnTarget("MobHuman");
        var target = STarget!.Value;
        var state = Comp<MobStateComponent>();
        var damage = SEntMan.System<DamageableSystem>();

        if (initialState == MobState.Dead)
        {
            var thresholds = SEntMan.System<MobThresholdSystem>();
            var critical = thresholds.GetThresholdForState(target, MobState.Critical);
            var lethal = thresholds.GetThresholdForState(target, MobState.Dead);
            var blunt = ProtoMan.Index(Blunt);
            var patient = SEntity<DamageableComponent>(target).AsNullable();

            // Kill the patient, then heal enough damage for a shock to revive them.
            await Server.WaitPost(() => damage.SetDamage(patient, new DamageSpecifier(blunt, lethal)));
            await RunTicks(3);
            await Server.WaitPost(() => damage.SetDamage(patient, new DamageSpecifier(blunt, (critical + lethal) / 2)));
            await RunTicks(3);
        }

        var defib = await PlaceInHands("Defibrillator", enableToggleable: true);
        var device = ToServer(defib);
        var settings = Comp<DefibrillatorComponent>(defib);
        var cost = Comp<PowerCellDrawComponent>(defib).UseCharge;
        var cells = SEntMan.System<PowerCellSystem>();
        var batteries = SEntMan.System<SharedBatterySystem>();
        var toggle = SEntMan.System<ItemToggleSystem>();
        var delay = SEntMan.System<UseDelaySystem>();
        await RunSeconds((float) settings.ZapDelay.TotalSeconds);

        Assert.That(cost, Is.Positive);
        var startCharge = shots * cost ?? batteries.GetCharge(device).MaxCharge;
        await Server.WaitPost(() =>
        {
            SEntMan.EnsureComponent<TestListenerComponent>(target);
            // Isolate the per-shock cost from standby drain during the do-after.
            cells.SetDrawEnabled(device, false);
            Assert.That(cells.TryGetBatteryFromSlot(device, out var battery), Is.True);
            batteries.SetCharge(battery!.Value.AsNullable(), startCharge);
        });

        Assert.That(state.CurrentState, Is.EqualTo(initialState));
        if (initialState == MobState.Alive)
            Assert.That(damage.GetTotalDamage(target), Is.EqualTo(FixedPoint2.Zero));

        Assert.That(toggle.IsActivated(device), Is.True);
        Assert.That(batteries.GetCharge(device).Charge, Is.EqualTo(startCharge));
        await Interact();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetEvents<TargetDefibrillatedEvent>(target), Has.Exactly(1).Items);
            Assert.That(batteries.GetCharge(device).Charge, Is.EqualTo(startCharge - cost));
            Assert.That(toggle.IsActivated(device), Is.EqualTo(startCharge - cost >= cost));
            Assert.That(delay.IsDelayed(device, settings.DelayId), Is.True);
            if (initialState == MobState.Dead)
                Assert.That(state.CurrentState, Is.EqualTo(MobState.Critical));
            else
            {
                Assert.That(state.CurrentState, Is.EqualTo(MobState.Alive));
                Assert.That(damage.GetTotalDamage(target), Is.GreaterThan(FixedPoint2.Zero));
            }
        }
    }
}
