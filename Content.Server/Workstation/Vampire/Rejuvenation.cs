using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;

namespace Content.Server.Workstation.Vampire;

public sealed partial class VampireSystem
{
    [Dependency] private DamageableSystem _rejuvenationDamage = default!;

    private const int RejuvenationCost = 20;
    private static readonly TimeSpan RejuvenationCooldown = TimeSpan.FromSeconds(30);

    private bool Rejuvenate(EntityUid actor, VampireComponent vampire, bool apply)
    {
        if (vampire.Blood < RejuvenationCost || vampire.NextHeal > Timing.CurTime ||
            !_mobs.IsAlive(actor) || !TryComp<DamageableComponent>(actor, out var damageable) ||
            !_rejuvenationDamage.TryGetDamageGreaterThan((actor, damageable), 0, out _))
            return false;

        if (!apply)
            return true;

        // A healing attempt can still be cancelled by BeforeDamageChangedEvent.
        var change = _rejuvenationDamage.HealDistributed((actor, damageable), -20, origin: actor);
        if (change.GetTotal() >= 0)
            return false;

        vampire.Blood -= RejuvenationCost;
        vampire.NextHeal = Timing.CurTime + RejuvenationCooldown;
        _popup.PopupEntity(Loc.GetString("ws-vampire-rejuvenated", ("cost", RejuvenationCost)), actor, actor);
        return true;
    }
}
