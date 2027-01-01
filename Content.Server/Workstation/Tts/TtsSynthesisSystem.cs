using System.Linq;
using System.Threading.Tasks;
using Content.Shared.GameTicking;
using Content.Shared.Workstation.Tts;
using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Tts;

/// <summary>Scopes the provider, pending requests and audio cache to one round and configuration.</summary>
public sealed partial class TtsSynthesisSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;

    private TtsSynthesisClient? _client;

    public override void Initialize()
    {
        base.Initialize();
        Subs.CVar(_config, TtsCVars.Enabled, _ => Reset());
        Subs.CVar(_config, TtsCVars.Endpoint, _ => Reset());
        Subs.CVar(_config, TtsCVars.Provider, _ => Reset());
        Subs.CVar(_config, TtsCVars.ApiKey, _ => Reset());
        Subs.CVar(_config, TtsCVars.TimeoutSeconds, _ => Reset());
        Subs.CVar(_config, TtsCVars.CacheSize, _ => Reset());
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Reset());
        Reset();
    }

    public override void Shutdown()
    {
        SetClient(null);
        base.Shutdown();
    }

    private void Reset()
    {
        SetClient(null);
        if (!_config.GetCVar(TtsCVars.Enabled))
            return;

        var url = _config.GetCVar(TtsCVars.Endpoint);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
            endpoint.UserInfo.Length != 0 ||
            (endpoint.Scheme != Uri.UriSchemeHttps && !(endpoint.Scheme == Uri.UriSchemeHttp && endpoint.IsLoopback)))
        {
            Log.Warning("TTS requires an HTTPS endpoint or a local HTTP server. Speech synthesis is disabled.");
            return;
        }

        var provider = _config.GetCVar(TtsCVars.Provider);
        var key = _config.GetCVar(TtsCVars.ApiKey);
        if (provider is not ("json" or "ntts") ||
            provider == "ntts" && (string.IsNullOrWhiteSpace(key) || key.Any(char.IsWhiteSpace) ||
                                   endpoint.Query.Length > 0 || endpoint.Fragment.Length > 0))
        {
            Log.Warning("Invalid TTS provider configuration. Check provider, endpoint and API key.");
            return;
        }

        SetClient(new TtsSynthesisClient(endpoint,
            key,
            _config.GetCVar(TtsCVars.TimeoutSeconds),
            _config.GetCVar(TtsCVars.CacheSize), ntts: provider == "ntts"));
    }

    internal void SetClient(TtsSynthesisClient? client)
    {
        _client?.Dispose();
        _client = client;
    }

    /// <summary>Accepts plain, listener-appropriate text. A null result leaves chat text-only.</summary>
    public Task<byte[]?> SynthesizeAsync(string speaker, string text)
    {
        return _client?.SynthesizeAsync(speaker, text) ?? Task.FromResult<byte[]?>(null);
    }
}
