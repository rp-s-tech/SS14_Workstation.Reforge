using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Jobs;

[CVarDefs]
public static class WorkstationJobCVars
{
    /// <summary>
    /// Add extra crew positions when initializing a station. Does not
    /// change slots or remove already assigned crew on a running station.
    /// </summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.jobs_enabled", true, CVar.SERVERONLY);

    /// <summary>Specialist slots are set at station setup. Procedure permissions are checked live.</summary>
    public static readonly CVarDef<bool> MedicalSpecialistsEnabled =
        CVarDef.Create("workstation.medical_specialists_enabled", false, CVar.SERVERONLY);
}
