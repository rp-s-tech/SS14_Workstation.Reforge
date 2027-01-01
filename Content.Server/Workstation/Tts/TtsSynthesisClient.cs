using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Shared.Workstation.Tts;

namespace Content.Server.Workstation.Tts;

/// <summary>One provider configuration. No entity or session references cross the HTTP boundary.</summary>
internal sealed class TtsSynthesisClient : IDisposable
{
    private const int MaxPending = 32;
    private const int MaxConcurrent = 4;
    private readonly record struct CacheKey(string Speaker, string TextHash);

    private readonly Uri _endpoint;
    private readonly string _apiKey;
    private readonly TimeSpan _timeout;
    private readonly int _cacheSize;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly SemaphoreSlim _slots;
    private readonly bool _ntts;
    private readonly Stopwatch _lastRequest = new();
    private readonly Dictionary<CacheKey, Task<byte[]?>> _pending = new();
    private readonly Dictionary<CacheKey, byte[]> _cache = new();
    private readonly Queue<CacheKey> _order = new();
    private readonly object _gate = new();
    private bool _disposed;

    public TtsSynthesisClient(Uri endpoint, string apiKey, int timeoutSeconds, int cacheSize,
        HttpMessageHandler? handler = null, bool ntts = false)
    {
        _ntts = ntts;
        _slots = new SemaphoreSlim(ntts ? 1 : MaxConcurrent);
        _endpoint = endpoint;
        _apiKey = apiKey;
        _timeout = TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 1, 30));
        _cacheSize = Math.Clamp(cacheSize, 0, 256);
        _http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        })
        {
            // Bound JSON buffering, including chunked responses. The request deadline includes queue time.
            MaxResponseContentBufferSize = 2 * TtsAudioEvent.MaxBytes,
            Timeout = Timeout.InfiniteTimeSpan,
        };
    }

    public Task<byte[]?> SynthesizeAsync(string speaker, string text)
    {
        if (string.IsNullOrWhiteSpace(speaker) || string.IsNullOrWhiteSpace(text) || text.Length > (_ntts ? 500 : 512))
            return Task.FromResult<byte[]?>(null);

        var key = new CacheKey(speaker, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        TaskCompletionSource<byte[]?> completion;
        CancellationTokenSource deadline;
        lock (_gate)
        {
            if (_disposed)
                return Task.FromResult<byte[]?>(null);
            if (_cache.TryGetValue(key, out var cached))
                return Task.FromResult<byte[]?>(cached);
            if (_pending.TryGetValue(key, out var pending))
                return pending;
            if (_pending.Count >= MaxPending)
                return Task.FromResult<byte[]?>(null);

            completion = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending.Add(key, completion.Task);
            deadline = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);
            deadline.CancelAfter(_timeout);
        }

        _ = CompleteAsync(key, text, completion, deadline);
        return completion.Task;
    }

    private async Task CompleteAsync(CacheKey key, string text, TaskCompletionSource<byte[]?> completion,
        CancellationTokenSource deadline)
    {
        byte[]? audio = null;
        try
        {
            await _slots.WaitAsync(deadline.Token).ConfigureAwait(false);
            try
            {
                audio = await RequestAsync(key.Speaker, text, deadline.Token).ConfigureAwait(false);
            }
            finally
            {
                _slots.Release();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or
                                   JsonException or ObjectDisposedException)
        {
            // Do not log request data, response bodies or transport exceptions containing the provider URL.
        }
        finally
        {
            lock (_gate)
            {
                _pending.Remove(key);
                if (_disposed || deadline.IsCancellationRequested)
                    audio = null;
                if (audio != null && _cacheSize > 0)
                {
                    if (_order.Count >= _cacheSize)
                        _cache.Remove(_order.Dequeue());
                    _cache.Add(key, audio);
                    _order.Enqueue(key);
                }

                completion.SetResult(audio);
            }
            deadline.Dispose();
        }
    }

    private async Task<byte[]?> RequestAsync(string speaker, string text, CancellationToken token)
    {
        if (_ntts)
            return await RequestNttsAsync(speaker, text, token).ConfigureAwait(false);

        var body = new
        {
            api_token = _apiKey,
            speaker,
            text = $"<speak>{SecurityElement.Escape(text)}</speak>",
            ssml = true,
            word_ts = false,
            put_accent = true,
            put_yo = false,
            sample_rate = TtsAudioValidator.SampleRate,
            format = "ogg",
        };
        using var response = await _http.PostAsJsonAsync(_endpoint, body, token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            return null;

        var bytes = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
        using var json = JsonDocument.Parse(bytes);
        if (json.RootElement.ValueKind != JsonValueKind.Object ||
            !json.RootElement.TryGetProperty("results", out var results) ||
            results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0 ||
            results[0].ValueKind != JsonValueKind.Object ||
            !results[0].TryGetProperty("audio", out var encoded) || encoded.ValueKind != JsonValueKind.String ||
            !encoded.TryGetBytesFromBase64(out var audio))
            return null;

        return TtsAudioValidator.IsValid(audio) ? audio : null;
    }

    // The single nTTS slot covers the delay and HTTP request. Cached or shared clips never use it.
    private async Task<byte[]?> RequestNttsAsync(string speaker, string text, CancellationToken token)
    {
        var delay = TimeSpan.FromMilliseconds(1050) - _lastRequest.Elapsed;
        if (_lastRequest.IsRunning && delay > TimeSpan.Zero)
            await Task.Delay(delay, token).ConfigureAwait(false);

        var url = $"{_endpoint.AbsoluteUri}?speaker={Uri.EscapeDataString(speaker)}&text={Uri.EscapeDataString(text)}&ext=ogg";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.UserAgent.ParseAdd("SS14-Workstation/1.0");
        _lastRequest.Restart();
        using var response = await _http.SendAsync(request, token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            return null;

        var audio = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
        return TtsAudioValidator.IsValid(audio) ? audio : null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _cache.Clear();
            _order.Clear();
        }

        _shutdown.Cancel();
        _shutdown.Dispose();
        _http.Dispose();
    }
}
