using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.Vampire;

public sealed partial class VampireSystem
{
    [Dependency] private BodySystem _holyBody = default!;
    [Dependency] private SharedJobSystem _holyJobs = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    private static readonly ProtoId<ReagentPrototype> HolyWater = "Holywater";

    private bool IsChaplain(EntityUid actor)
        => _minds.TryGetMind(actor, out var mind, out var data) &&
           data.OwnedEntity == actor && !data.IsVisitingEntity &&
           _holyJobs.MindTryGetJob(mind, out var job) && job.ID == "Chaplain";

    private bool Protected(EntityUid target) => IsChaplain(target) || HasHolyWater(target);

    private bool CanCleanse(EntityUid actor, EntityUid target)
        => HasComp<VampireThrallComponent>(target) && _mobs.IsAlive(target) &&
           _mobs.IsAlive(actor) && IsChaplain(actor);

    private bool HasHolyWater(EntityUid actor)
    {
        // Check the actual ingestion and injection paths, never carried bottles or spilled reagents.
        if (TryComp<BloodstreamComponent>(actor, out var blood) &&
            (ContainsHolyWater(actor, blood.BloodSolutionName) ||
             ContainsHolyWater(actor, blood.MetabolitesSolutionName)))
            return true;

        foreach (var stomach in _holyBody.EnumerateOrgans<StomachComponent>(actor))
        {
            if (ContainsHolyWater(stomach.Owner, StomachSystem.DefaultSolutionName))
                return true;
        }

        return false;
    }

    private bool ContainsHolyWater(EntityUid owner, string name)
        => _solutions.TryGetSolution(owner, name, out _, out var solution) &&
           solution.GetTotalPrototypeQuantity(HolyWater) > 0;

    private void HolyTick(EntityUid actor, VampireComponent vampire)
    {
        if (vampire.Blood <= 0 || Timing.CurTime < vampire.NextHoly || !HasHolyWater(actor))
            return;

        var lost = Math.Min(10, vampire.Blood);
        vampire.Blood -= lost;
        vampire.NextHoly = Timing.CurTime + TimeSpan.FromSeconds(10);
        _popup.PopupEntity(Loc.GetString("ws-vampire-holy-drain", ("amount", lost)), actor, actor,
            PopupType.MediumCaution);
    }
}
