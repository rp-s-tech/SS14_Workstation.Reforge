using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Surgery;

[Serializable, NetSerializable]
public enum SurgeryStep : byte
{
    Incise,
    Retract,
    StopBleeding,
    Extract,
    Close,
}

[Serializable, NetSerializable]
public sealed partial class SurgeryDoAfterEvent : DoAfterEvent
{
    public readonly SurgeryStep Step;
    public readonly uint Revision;

    public SurgeryDoAfterEvent(SurgeryStep step, uint revision)
    {
        Step = step;
        Revision = revision;
    }

    public override DoAfterEvent Clone() => new SurgeryDoAfterEvent(Step, Revision);
}
