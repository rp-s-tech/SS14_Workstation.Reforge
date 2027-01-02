using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Medical;

[Serializable, NetSerializable]
public sealed partial class AutopsyDoAfterEvent : SimpleDoAfterEvent;
