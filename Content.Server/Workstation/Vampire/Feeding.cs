using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.Popups;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server.Workstation.Vampire;

// The cooldown belongs to the victim, even when a different vampire tries to feed.
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class VampireBiteComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextBite;
}

public sealed partial class VampireSystem
{
    [Dependency] private BloodstreamSystem _feedingBloodstream = default!;

    private const int BiteVolume = 20;

    private bool Feed(EntityUid actor, EntityUid target, VampireComponent vampire, bool apply)
    {
        if (actor == target || !HasComp<HumanoidProfileComponent>(target) ||
            !_mobs.IsAlive(target) || !_minds.TryGetMind(target, out _, out var mind) ||
            mind.OwnedEntity != target || mind.IsVisitingEntity ||
            TryComp<VampireBiteComponent>(target, out var bite) && bite.NextBite > Timing.CurTime ||
            !TryComp<BloodstreamComponent>(target, out var stream) || !stream.BloodIncreaseEnabled ||
            stream.BloodReferenceSolution.Volume <= 0 ||
            !_solutions.TryGetSolution(target, stream.BloodSolutionName, out var source, out var solution))
            return false;

        // BloodstreamSystem regulates each native reagent separately and can report
        // success even on a partial drain. Check the exact dose before touching it.
        var ratio = BiteVolume / (float) stream.BloodReferenceSolution.Volume;
        var dose = FixedPoint2.Zero;
        foreach (var (reagent, quantity) in stream.BloodReferenceSolution)
        {
            var portion = quantity * ratio;
            if (solution.GetReagentQuantity(reagent) < portion ||
                (solution.GetTotalPrototypeQuantity(reagent.Prototype) - portion) * 2 < quantity)
                return false;

            dose += portion;
        }

        if (dose != BiteVolume)
            return false;

        if (!apply)
            return true;

        if (!_feedingBloodstream.TryModifyBloodLevel((target, stream), -BiteVolume))
            return false;

        EnsureComp<VampireBiteComponent>(target).NextBite = Timing.CurTime + TimeSpan.FromMinutes(1);
        vampire.Total += BiteVolume;
        vampire.Blood += BiteVolume;
        vampire.Victims.Add(target);
        _solutions.UpdateChemicals(source.Value, needsReactionsProcessing: false);
        _popup.PopupEntity(Loc.GetString("ws-vampire-bite-victim"), target, target, PopupType.MediumCaution);
        return true;
    }
}
