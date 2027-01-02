using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;

namespace Content.Server.Workstation.Vampire;

public sealed partial class VampireSystem
{
    [Dependency] private SharedStunSystem _hypnosisStun = default!;
    [Dependency] private StatusEffectsSystem _hypnosisStatus = default!;

    private const int HypnosisCost = 20;

    private bool Hypnotize(EntityUid actor, EntityUid target, VampireComponent vampire, bool apply)
    {
        if (actor == target || vampire.Blood < HypnosisCost || Timing.CurTime < vampire.NextHypnosis ||
            !_mobs.IsAlive(target) || !_minds.TryGetMind(target, out _, out var mind) ||
            mind.OwnedEntity != target || mind.IsVisitingEntity ||
            HasComp<StunnedComponent>(target) ||
            _hypnosisStatus.TryGetStatusEffect(target, SharedStunSystem.StunId, out _))
            return false;

        if (!apply)
            return _hypnosisStatus.CanAddStatusEffect(target, SharedStunSystem.StunId);

        // The target may have gained stun immunity during the channel.
        if (!_hypnosisStun.TryUpdateParalyzeDuration(target, TimeSpan.FromSeconds(4)))
            return false;

        vampire.Blood -= HypnosisCost;
        vampire.NextHypnosis = Timing.CurTime + TimeSpan.FromSeconds(30);
        _popup.PopupEntity(Loc.GetString("ws-vampire-hypnosis-victim"), target, target, PopupType.MediumCaution);
        return true;
    }
}
