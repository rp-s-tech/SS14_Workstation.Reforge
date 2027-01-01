using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Tts;

[Serializable, NetSerializable]
public enum TtsChannel : byte
{
    Local,
    Whisper,
    Radio,
    Announcement,
    Preview,
}

/// <summary>Server to eligible listeners. A null source denotes non-positional playback.</summary>
[Serializable, NetSerializable]
public sealed class TtsAudioEvent(byte[] audio, NetEntity? source, TtsChannel channel) : EntityEventArgs
{
    public const int MaxBytes = 512 * 1024;
    public const int MaxSeconds = 30;

    public readonly byte[] Audio = audio;
    public readonly NetEntity? Source = source;
    public readonly TtsChannel Channel = channel;
}

/// <summary>Clients select a voice. Only the server chooses the preview text.</summary>
[Serializable, NetSerializable]
public sealed class TtsPreviewEvent(string voiceId) : EntityEventArgs
{
    public readonly string VoiceId = voiceId;
}

/// <summary>Client to server subscription for the current connection.</summary>
[Serializable, NetSerializable]
public sealed class TtsEnabledEvent(bool enabled) : EntityEventArgs
{
    public readonly bool Enabled = enabled;
}
