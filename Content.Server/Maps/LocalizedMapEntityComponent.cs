namespace Content.Server.Maps;

/// <summary>
/// Localized overrides for a placed entity's display text. Leave identifiers on the original components.
/// </summary>
[RegisterComponent]
public sealed partial class LocalizedMapEntityComponent : Component
{
    [DataField("name")]
    public LocId? NameId;

    [DataField("desc")]
    public LocId? DescriptionId;
}
