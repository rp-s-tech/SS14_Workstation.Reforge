using Robust.Shared.Configuration;

namespace Content.Server.Workstation.StationGoals;

[CVarDefs]
public static class StationGoalCVars
{
    /// <summary>Automatically choose a station goal at round start. Admin orders remain available.</summary>
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("station_goals.enabled", true, CVar.SERVERONLY);

    /// <summary>Comma-separated active preset IDs. Empty disables automatic selection.</summary>
    public static readonly CVarDef<string> AllowedPresets =
        CVarDef.Create("station_goals.allowed_presets", "Extended,Greenshift,Dynamic,Secret,Traitor", CVar.SERVERONLY);

    /// <summary>Inclusive minimum crew per station. Empty stations are always skipped.</summary>
    public static readonly CVarDef<int> MinPlayers =
        CVarDef.Create("station_goals.min_players", 1, CVar.SERVERONLY);

    /// <summary>Inclusive maximum crew per station. Zero means no upper limit.</summary>
    public static readonly CVarDef<int> MaxPlayers =
        CVarDef.Create("station_goals.max_players", 0, CVar.SERVERONLY);
}
