using Robust.Shared.GameStates;

namespace Content.Shared.Warps;

/// <summary>
/// Allows ghosts etc to warp to this entity by name.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WarpPointComponent : Component
{
    [DataField]
    public LocId? Location;

    // A user-supplied label must remain literal even when it happens to match a Fluent key.
    public bool CustomLabel;

    public string? GetDisplayName(ILocalizationManager loc)
    {
        if (Location is not { } id)
            return null;

        return !CustomLabel && loc.TryGetString(id, out var value) ? value : id.Id;
    }

    /// <summary>
    /// If true, ghosts warping to this entity will begin following it.
    /// </summary>
    [DataField]
    public bool Follow;
}
