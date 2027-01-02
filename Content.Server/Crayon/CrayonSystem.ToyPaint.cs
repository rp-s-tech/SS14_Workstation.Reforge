using Content.Shared.Crayon;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Weapons.Melee.EnergySword;

namespace Content.Server.Crayon;

public sealed partial class CrayonSystem
{
    [Dependency] private EnergySwordSystem _swords = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;

    [SubscribeLocalEvent]
    private void OnExaminePaint(Entity<CrayonComponent> ent, ref ExaminedEvent args)
    {
        if (args.IsInDetailsRange)
            args.PushMarkup(Loc.GetString("ws-crayon-toy-sword-hint"));
    }

    [SubscribeLocalEvent]
    private void OnExamineToy(Entity<EnergySwordComponent> ent, ref ExaminedEvent args)
    {
        if (args.IsInDetailsRange && _swords.CanPaintToy(ent.Owner))
            args.PushMarkup(Loc.GetString("ws-toy-sword-paint-instructions"));
    }

    // Claim a reachable toy before the fallback crayon interaction draws on the floor.
    [SubscribeLocalEvent]
    private void OnStartPainting(Entity<CrayonComponent> ent, ref BeforeRangedInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target || !_swords.CanPaintToy(target))
            return;

        args.Handled = true;
        if (_charges.IsEmpty(ent.Owner))
        {
            _popup.PopupEntity(Loc.GetString("crayon-interact-not-enough-left-text"), ent.Owner, args.User);
            return;
        }

        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, 3f,
            new PaintToySwordDoAfterEvent(ent.Comp.Color), ent.Owner, target, ent.Owner)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
        });
    }

    [SubscribeLocalEvent]
    private void OnFinishPainting(Entity<CrayonComponent> ent, ref PaintToySwordDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Target is not { } target || TerminatingOrDeleted(target) ||
            !_swords.CanPaintToy(target) || !_charges.TryUseCharge(ent.Owner))
            return;

        args.Handled = true;
        _swords.PaintToy(target, args.Pigment);
        _popup.PopupEntity(Loc.GetString("ws-crayon-toy-sword-painted"), target, args.User);
        if (ent.Comp.DeleteEmpty && _charges.IsEmpty(ent.Owner))
            UseUpCrayon(ent.Owner, args.User);
    }
}
