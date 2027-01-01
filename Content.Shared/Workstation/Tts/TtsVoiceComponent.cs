namespace Content.Shared.Workstation.Tts;

/// <summary>
/// Voice assigned to a speaker or a temporary override on a voice mask.
/// Do not replicate the underlying identity of a masked speaker to listeners.
/// </summary>
[RegisterComponent]
public sealed partial class TtsVoiceComponent : Component
{
    [DataField]
    public string? VoiceId;
}
