using Content.Shared.DoAfter;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Vampire;

[Serializable, NetSerializable]
public enum VampireRite : byte
{
    Feed,
    Bind,
    Hypnotize,
    Rejuvenate,
    Cleanse,
}

[Serializable, NetSerializable]
public sealed partial class VampireRiteDoAfterEvent : DoAfterEvent
{
    public readonly VampireRite Rite;

    // Keep the original identities on the server, including for a priest performing a cleansing.
    [NonSerialized] public readonly EntityUid ActorMind;
    [NonSerialized] public readonly NetUserId? ActorOwner;
    [NonSerialized] public readonly EntityUid TargetMind;
    [NonSerialized] public readonly NetUserId? TargetOwner;
    [NonSerialized] public readonly EntityCoordinates TargetPosition;
    [NonSerialized] public readonly uint ActorRevision;
    [NonSerialized] public readonly uint TargetRevision;

    public VampireRiteDoAfterEvent(VampireRite rite, EntityUid actorMind, NetUserId? actorOwner,
        EntityUid targetMind, NetUserId? targetOwner, EntityCoordinates targetPosition,
        uint actorRevision, uint targetRevision)
    {
        Rite = rite;
        ActorMind = actorMind;
        ActorOwner = actorOwner;
        TargetMind = targetMind;
        TargetOwner = targetOwner;
        TargetPosition = targetPosition;
        ActorRevision = actorRevision;
        TargetRevision = targetRevision;
    }

    public override DoAfterEvent Clone() =>
        new VampireRiteDoAfterEvent(Rite, ActorMind, ActorOwner, TargetMind, TargetOwner, TargetPosition,
            ActorRevision, TargetRevision);
}
