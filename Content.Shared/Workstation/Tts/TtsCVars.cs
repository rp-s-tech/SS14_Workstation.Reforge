using Robust.Shared.Configuration;

namespace Content.Shared.Workstation.Tts;

[CVarDefs]
public static class TtsCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("tts.enabled", false, CVar.SERVER | CVar.REPLICATED);

    // The client receives audio, never the provider URL, credentials or synthesis request.
    public static readonly CVarDef<string> Provider =
        CVarDef.Create("tts.provider", "json", CVar.SERVERONLY);

    public static readonly CVarDef<string> Endpoint =
        CVarDef.Create("tts.endpoint", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);

    public static readonly CVarDef<string> ApiKey =
        CVarDef.Create("tts.api_key", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);

    public static readonly CVarDef<string> DefaultVoice =
        CVarDef.Create("tts.default_voice", "johnny", CVar.SERVERONLY);

    public static readonly CVarDef<string> MaskVoice =
        CVarDef.Create("tts.mask_voice", "gman", CVar.SERVERONLY);

    public static readonly CVarDef<string> AnnouncementVoice =
        CVarDef.Create("tts.announcement_voice", "adjutant", CVar.SERVERONLY);

    public static readonly CVarDef<int> TimeoutSeconds =
        CVarDef.Create("tts.timeout_seconds", 8, CVar.SERVERONLY);

    public static readonly CVarDef<int> CacheSize =
        CVarDef.Create("tts.cache_size", 128, CVar.SERVERONLY);

    public static readonly CVarDef<bool> ClientEnabled =
        CVarDef.Create("tts.client_enabled", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    // Linear gains, 0 (muted) to 1 (full volume).
    public static readonly CVarDef<float> Volume =
        CVarDef.Create("tts.volume", 0.5f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> RadioVolume =
        CVarDef.Create("tts.radio_volume", 0.5f, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<float> AnnouncementVolume =
        CVarDef.Create("tts.announcement_volume", 0.5f, CVar.CLIENTONLY | CVar.ARCHIVE);
}
