using Robust.Shared.Prototypes;

namespace Content.Shared.Workstation.Tts;

/// <summary>
/// The profile stores a stable ID independently of the provider's speaker name.
/// </summary>
[Prototype]
public sealed partial class TtsVoicePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public string Speaker = default!;

    /// <summary>Localization key displayed in the character editor.</summary>
    [DataField(required: true)]
    public string Name = default!;
}
