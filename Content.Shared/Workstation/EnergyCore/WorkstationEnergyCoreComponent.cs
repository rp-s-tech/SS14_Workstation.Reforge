namespace Content.Shared.Workstation.EnergyCore;

[RegisterComponent]
public sealed partial class WorkstationEnergyCoreComponent : Component
{
    /// <summary>Maximum available output while generating, in watts.</summary>
    [DataField]
    public float OutputWatts = 100_000f;

    /// <summary>Frezon required per second of operation.</summary>
    [DataField]
    public float MolesPerSecond = 1f;

    [ViewVariables]
    public bool Generating;

    [ViewVariables]
    public EntityUid? Controller;

    [ViewVariables]
    public TimeSpan NextConsumption;
}
