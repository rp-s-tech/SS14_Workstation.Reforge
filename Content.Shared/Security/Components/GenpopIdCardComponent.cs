using Robust.Shared.GameStates;

namespace Content.Shared.Security.Components;

/// <summary>
/// This is used for storing information about a Genpop ID in order to correctly display it on examine.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class GenpopIdCardComponent : Component
{
    /// <summary>
    /// The crime committed, as a string.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string Crime = string.Empty;

    /// <summary>
    /// The length of the sentence. Only the expiry timestamp moves when paused.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan SentenceDuration;
}
