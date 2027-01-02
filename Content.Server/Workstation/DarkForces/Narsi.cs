using Content.Shared.Damage.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Player;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private DamageableSystem _narsiDamage = default!;
    [Dependency] private SharedJobSystem _narsiJobs = default!;

    private const float OfferingRange = 2.5f;

    private bool Offer(EntityUid actor, EntityUid target, DarkForcesRuleComponent rule, bool apply)
    {
        // A ghost may have left the body. An unplayed corpse is not an offering.
        if (!HasComp<HumanoidProfileComponent>(target) ||
            !_mobs.IsDead(target) ||
            !_minds.TryGetLastMind(target, out var mind) ||
            (_narsiJobs.MindTryGetJob(mind.Value.Owner, out var job) && job.ID == "Chaplain") ||
            rule.Altar is not { } altar ||
            TerminatingOrDeleted(altar) ||
            !_interaction.InRangeAndAccessible(actor, altar, OfferingRange) ||
            !_interaction.InRangeAndAccessible(target, altar, OfferingRange))
            return false;

        if (apply)
        {
            // Only the officiant changes. Leave the body and its mind eligible for revival.
            _narsiDamage.HealDistributed(actor, -15, origin: actor);
            // The officiant already sees the progress popup at this location.
            _popup.PopupEntity(Loc.GetString("workstation-narsi-offering"), altar,
                Filter.PvsExcept(actor), true, PopupType.MediumCaution);
        }

        return true;
    }
}
