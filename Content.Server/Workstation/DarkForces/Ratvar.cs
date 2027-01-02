using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Power.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private BatterySystem _ratvarBatteries = default!;

    private const float SiphonJoules = 500f;
    private static readonly EntProtoId SiphonSparks = "EffectSparks";

    private bool Siphon(EntityUid actor, EntityUid target, DarkForcesRuleComponent rule, bool apply)
    {
        if (!TryComp<ApcComponent>(target, out var apc) || !apc.MainBreakerEnabled || apc.TripFlag ||
            !TryComp<PowerNetworkBatteryComponent>(target, out var network) || !network.Enabled || !network.CanDischarge ||
            !TryComp<BatteryComponent>(target, out var battery))
            return false;

        var transform = Transform(target);
        if (!transform.Anchored || _stations.GetOwningStation(target, transform) == null)
            return false;

        // A connected APC can run on reserves during a blackout. Drain its own battery,
        // not the power solver's transient copy, which is refreshed on the next sync.
        if (!apply)
            return _ratvarBatteries.GetCharge((target, battery)) >= SiphonJoules;

        if (!_ratvarBatteries.TryUseCharge((target, battery), SiphonJoules))
            return false;

        SpawnAttachedTo(SiphonSparks, transform.Coordinates);
        _popup.PopupEntity(Loc.GetString("workstation-ratvar-siphon", ("energy", (int) SiphonJoules)),
            target, Filter.PvsExcept(actor), true, PopupType.MediumCaution);
        return true;
    }
}
