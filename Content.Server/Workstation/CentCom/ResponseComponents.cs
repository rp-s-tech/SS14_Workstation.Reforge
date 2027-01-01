using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.CentCom;

/// <summary>One regular ghost-role spawner, released only after an administrator approves a request.</summary>
[RegisterComponent]
public sealed partial class ResponseMarkerComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Spawner;

    [DataField]
    public bool Cburn;

    public bool Used;
}

[RegisterComponent]
public sealed partial class ResponseIntakeComponent : Component;
