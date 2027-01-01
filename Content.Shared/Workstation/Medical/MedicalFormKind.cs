using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Medical;

[Serializable, NetSerializable]
public enum MedicalFormKind : byte
{
    Record,
    Referral,
    Prescription,
    Discharge,
}
