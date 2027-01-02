using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.DarkForces;

[Serializable, NetSerializable]
public enum DarkRite : byte
{
    Deploy,
    Contribute,
    Finish,
}

[Serializable, NetSerializable]
public sealed partial class DarkRiteDoAfterEvent : DoAfterEvent
{
    public readonly DarkRite Rite;

    // Only the server checks that the actor still belongs to the original rule.
    [NonSerialized] public readonly EntityUid Rule;

    public DarkRiteDoAfterEvent(DarkRite rite, EntityUid rule)
    {
        Rite = rite;
        Rule = rule;
    }

    public override DoAfterEvent Clone() => new DarkRiteDoAfterEvent(Rite, Rule);
}
