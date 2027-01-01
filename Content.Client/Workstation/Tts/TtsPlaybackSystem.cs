using System.IO;
using Content.Shared.Chat;
using Content.Shared.GameTicking;
using Content.Shared.Workstation.Tts;
using Robust.Client;
using Robust.Client.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Client.Workstation.Tts;

/// <summary>
/// Keeps speech ordered per speaker. Radio, announcements and voice previews each
/// have their own non-positional queue. No synthesized audio is written to disk.
/// </summary>
public sealed partial class TtsPlaybackSystem : EntitySystem
{
    [Dependency] private IAudioManager _manager = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private IBaseClient _client = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const int MaxConcurrent = 8;
    private const int MaxPending = 24;
    private const int MaxPerSpeaker = 6;
    private static readonly TimeSpan QueueLifetime = TimeSpan.FromSeconds(20);

    private readonly record struct Speaker(NetEntity? Source, TtsChannel Channel);
    private readonly record struct Pending(Speaker Speaker, TtsAudioEvent Message, TimeSpan Deadline);
    private readonly record struct Playing(Speaker Speaker, TtsChannel Channel, EntityUid Entity,
        AudioStream Stream, TimeSpan End);

    private readonly List<Pending> _pending = new();
    private readonly List<Playing> _playing = new();
    private bool _subscribed;
    private bool _listenerChanged;
    private ClientRunLevel _level;

    public override void Initialize()
    {
        base.Initialize();
        UpdatesOutsidePrediction = true;
        SubscribeNetworkEvent<TtsAudioEvent>(OnAudio);
        SubscribeNetworkEvent<RoundRestartCleanupEvent>(_ => Reset());
        SubscribeLocalEvent<LocalPlayerDetachedEvent>(_ =>
        {
            // Do not play the previous body's conversations after a transfer.
            // Defer entity deletion until the current detach operation finishes.
            _pending.Clear();
            _listenerChanged = true;
        });
    }

    public override void Shutdown()
    {
        Reset();
        base.Shutdown();
    }

    private void Reset()
    {
        _subscribed = false;
        _pending.Clear();
        for (var i = _playing.Count - 1; i >= 0; i--)
            Stop(i);
    }

    private void Stop(int index)
    {
        var item = _playing[index];
        _playing.RemoveAt(index);
        // AudioSystem releases the OpenAL source during component shutdown.
        // Detach it synchronously before freeing the backing stream.
        if (!TerminatingOrDeleted(item.Entity))
            Del(item.Entity);
        item.Stream.Dispose();
    }

    private float Gain(TtsChannel channel)
    {
        var value = channel switch
        {
            TtsChannel.Radio => _cfg.GetCVar(TtsCVars.RadioVolume),
            TtsChannel.Announcement => _cfg.GetCVar(TtsCVars.AnnouncementVolume),
            TtsChannel.Local or TtsChannel.Preview or TtsChannel.Whisper => _cfg.GetCVar(TtsCVars.Volume),
            _ => 0f,
        };
        if (!float.IsFinite(value))
            return 0f;

        return Math.Clamp(value, 0f, 1f) * (channel == TtsChannel.Whisper ? 0.25f : 1f);
    }

    private void OnAudio(TtsAudioEvent message)
    {
        if (!_subscribed || Gain(message.Channel) <= 0f || message.Audio == null || !TtsAudioValidator.IsValid(message.Audio))
            return;

        var positional = message.Channel is TtsChannel.Local or TtsChannel.Whisper;
        if (positional != message.Source.HasValue)
            return;

        var speaker = new Speaker(message.Source, positional ? TtsChannel.Local : message.Channel);
        if (message.Channel == TtsChannel.Preview)
        {
            // Picking a new voice replaces the previous sample immediately.
            _pending.RemoveAll(p => p.Speaker == speaker);
            for (var i = _playing.Count - 1; i >= 0; i--)
            {
                if (_playing[i].Speaker == speaker)
                    Stop(i);
            }
        }

        var count = 0;
        foreach (var item in _pending)
        {
            if (item.Speaker == speaker && ++count >= MaxPerSpeaker)
                return;
        }

        if (_pending.Count < MaxPending)
            _pending.Add(new Pending(speaker, message, _timing.RealTime + QueueLifetime));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!_timing.IsFirstTimePredicted)
            return;

        var level = _client.RunLevel;
        var connected = level is ClientRunLevel.Connected or ClientRunLevel.InGame;
        var enabled = connected && _cfg.GetCVar(TtsCVars.Enabled) && _cfg.GetCVar(TtsCVars.ClientEnabled);
        if (_subscribed != enabled || (_level != level && enabled))
        {
            if (!enabled)
                Reset();
            if (connected)
                RaiseNetworkEvent(new TtsEnabledEvent(enabled));
            _subscribed = enabled;
        }
        _level = level;

        if (!enabled)
            return;

        var now = _timing.RealTime;
        for (var i = _playing.Count - 1; i >= 0; i--)
        {
            var item = _playing[i];
            var gain = Gain(item.Channel);
            if (_listenerChanged || gain <= 0f || now >= item.End || TerminatingOrDeleted(item.Entity))
                Stop(i);
            else
                _audio.SetGain(item.Entity, gain);
        }
        _listenerChanged = false;

        // Bound synchronous decoding to one clip per tick, including invalid data.
        for (var i = 0; i < _pending.Count; i++)
        {
            var item = _pending[i];
            var gain = Gain(item.Message.Channel);
            if (gain <= 0f || now >= item.Deadline)
            {
                _pending.RemoveAt(i--);
                continue;
            }

            if (_playing.Count >= MaxConcurrent || IsPlaying(item.Speaker))
                continue;

            _pending.RemoveAt(i);
            Play(item, gain);
            break;
        }
    }

    private bool IsPlaying(Speaker speaker)
    {
        foreach (var item in _playing)
        {
            if (item.Speaker == speaker)
                return true;
        }

        return false;
    }

    private void Play(Pending item, float gain)
    {
        var message = item.Message;
        EntityUid? source = null;
        if (message.Source is { } net && (!TryGetEntity(net, out source) || TerminatingOrDeleted(source.Value)))
            return;

        AudioStream stream;
        try
        {
            using var input = new MemoryStream(message.Audio, writable: false);
            stream = _manager.LoadAudioOggVorbis(input);
        }
        catch (Exception)
        {
            // A malformed voice clip must not interrupt chat or the rest of the queue.
            Log.Warning("Could not decode TTS audio.");
            return;
        }

        try
        {
            var range = message.Channel == TtsChannel.Whisper
                ? SharedChatSystem.WhisperMuffledRange
                : SharedChatSystem.VoiceRange;
            var parameters = AudioParams.Default.WithVolume(SharedAudioSystem.GainToVolume(gain)).WithMaxDistance(range);
            var result = source is { } uid
                ? _audio.PlayEntity(stream, uid, null, parameters)
                : _audio.PlayGlobal(stream, null, parameters);
            if (result != null)
            {
                Log.Debug($"TTS playback {message.Channel}, {stream.Length.TotalMilliseconds:F0} ms, gain {gain:F2}");
                _playing.Add(new Playing(item.Speaker, message.Channel, result.Value.Entity, stream,
                    _timing.RealTime + stream.Length + TimeSpan.FromMilliseconds(50)));
                return;
            }
        }
        catch (Exception)
        {
            Log.Warning("Could not start TTS audio.");
        }
        stream.Dispose();
    }
}
