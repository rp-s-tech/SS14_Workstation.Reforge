namespace Content.Server.Workstation.StationGoals;

internal static class StationGoalModePolicy
{
    public static bool Allows(string? presetId, int crew, string allowedPresets, int minPlayers, int maxPlayers)
    {
        if (string.IsNullOrWhiteSpace(presetId) || crew <= 0 || minPlayers < 0 || crew < minPlayers
            || (maxPlayers != 0 && crew > maxPlayers))
            return false;

        foreach (var id in allowedPresets.Split(',', StringSplitOptions.TrimEntries))
        {
            if (id == presetId)
                return true;
        }

        return false;
    }
}
