using Robust.Shared.Prototypes;

namespace Content.Shared.Chat.Prototypes;

/// <summary>
/// Additional typed triggers for existing player emotes. This does not grant
/// an emote to entities that cannot use it, or change its radial menu entry.
/// </summary>
[Prototype]
public sealed partial class EmoteAliasesPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public Dictionary<ProtoId<EmotePrototype>, List<string>> Triggers = new();
}
