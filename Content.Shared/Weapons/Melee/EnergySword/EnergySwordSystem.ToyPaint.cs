using Content.Shared.DoAfter;
using Content.Shared.Toggleable;
using Robust.Shared.Serialization;

namespace Content.Shared.Weapons.Melee.EnergySword;

public sealed partial class EnergySwordSystem
{
    // Both real and toy swords have EnergySword. Only the plastic toy can be painted.
    public bool CanPaintToy(EntityUid uid)
    {
        return MetaData(uid).EntityPrototype?.ID == "ToySword" && HasComp<EnergySwordComponent>(uid);
    }

    public void PaintToy(EntityUid uid, Color color)
    {
        if (!CanPaintToy(uid))
            return;

        var sword = Comp<EnergySwordComponent>(uid);
        sword.ActivatedColor = color.WithAlpha(1f);
        Dirty(uid, sword);
        _appearance.SetData(uid, ToggleableVisuals.Color, sword.ActivatedColor);
    }
}

[Serializable, NetSerializable]
public sealed partial class PaintToySwordDoAfterEvent : DoAfterEvent
{
    // The rainbow crayon's palette can stay open while the player paints.
    public readonly Color Pigment;

    public PaintToySwordDoAfterEvent(Color pigment)
    {
        Pigment = pigment;
    }

    public override DoAfterEvent Clone() => new PaintToySwordDoAfterEvent(Pigment);
}
