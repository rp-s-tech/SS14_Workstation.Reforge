using Robust.Shared.Configuration;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.CentCom;

[CVarDefs]
public static class WorkstationCentComCVars
{
    /// <summary>
    /// Selects the layout when the shared Central Command grid is first loaded.
    /// Changing this setting does not move an active evacuation route.
    /// </summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.centcomm_enabled", true, CVar.SERVERONLY);

    public static readonly ResPath MapPath = new("/Maps/Workstation/centcomm.yml");
}
