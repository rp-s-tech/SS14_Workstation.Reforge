using Content.Shared.Humanoid;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private MovementModStatusSystem _pontificMovement = default!;
    [Dependency] private StatusEffectsSystem _pontificStatus = default!;

    private static readonly EntProtoId PontificMark = "WorkstationPontificMark";

    private bool Mark(EntityUid actor, EntityUid target, DarkForcesRuleComponent rule, bool apply)
    {
        if (actor == target || !HasComp<HumanoidProfileComponent>(target) || !_mobs.IsAlive(target) ||
            !_minds.TryGetMind(target, out _, out _))
            return false;

        if (!apply)
            return _pontificStatus.CanAddStatusEffect(target, PontificMark);

        // Keep the curse independent of flash and taser slowdowns. The rule tracks victims after it expires.
        if (!_pontificMovement.TryUpdateMovementSpeedModDuration(target, PontificMark, TimeSpan.FromSeconds(10), 0.65f))
            return false;

        _popup.PopupEntity(Loc.GetString("workstation-pontific-marked"), target, target, PopupType.MediumCaution);
        return true;
    }
}
