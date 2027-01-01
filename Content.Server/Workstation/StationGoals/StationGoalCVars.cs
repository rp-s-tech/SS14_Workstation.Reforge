using Robust.Shared.Configuration;

namespace Content.Server.Workstation.StationGoals;

[CVarDefs]
public static class StationGoalCVars
{
    /// <summary>Automatically choose a station goal at round start. Admin orders remain available.</summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("station_goals.enabled", true, CVar.SERVERONLY);
}
