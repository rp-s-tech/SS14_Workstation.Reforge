using System.Threading.Tasks;
using Content.Shared.GameTicking;
using Content.Shared.Implants.Components;
using Content.Shared.Inventory;
using Content.Shared.Speech.Components;
using Content.Shared.VoiceMask;
using Content.Shared.Workstation.Tts;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.Tts;

/// <summary>
/// Routes the final, audible version of a message to the sessions selected by chat.
/// Never derive an audience from PVS or from the original, unfiltered utterance.
/// </summary>
public sealed partial class TtsSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private TtsSynthesisSystem _synthesis = default!;

    private const int MaxPending = 6;
    private static readonly TimeSpan PreviewCooldown = TimeSpan.FromSeconds(2);
    private readonly Dictionary<ICommonSession, Listener> _listeners = new();
    private readonly HashSet<(EntityUid? Source, string Text, ICommonSession Listener)> _queued = new();
    private GameTick _queuedTick;

    private sealed class Listener
    {
        public bool Enabled;
        public TimeSpan NextPreview;
        public readonly Queue<Delivery> Pending = new();
    }

    private readonly record struct Delivery(
        Task<byte[]?> Audio,
        EntityUid? Body,
        EntityUid? Source,
        TtsChannel Channel);

    public override void Initialize()
    {
        base.Initialize();
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
        SubscribeNetworkEvent<TtsEnabledEvent>(OnSubscription);
        SubscribeNetworkEvent<TtsPreviewEvent>(OnPreview);
        SubscribeLocalEvent<PlayerDetachedEvent>(OnPlayerDetached);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => ClearPending());
        Subs.CVar(_config, TtsCVars.Enabled, _ => ClearPending());
        Subs.CVar(_config, TtsCVars.Endpoint, _ => ClearPending());
        Subs.CVar(_config, TtsCVars.Provider, _ => ClearPending());
        Subs.CVar(_config, TtsCVars.ApiKey, _ => ClearPending());
    }

    public override void Shutdown()
    {
        _players.PlayerStatusChanged -= OnPlayerStatusChanged;
        _listeners.Clear();
        _queued.Clear();
        base.Shutdown();
    }

    private void ClearPending()
    {
        foreach (var listener in _listeners.Values)
            listener.Pending.Clear();
        _queued.Clear();
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus is SessionStatus.Disconnected or SessionStatus.Zombie)
            _listeners.Remove(args.Session);
    }

    private void OnPlayerDetached(PlayerDetachedEvent args)
    {
        if (_listeners.TryGetValue(args.Player, out var listener))
            listener.Pending.Clear();
    }

    private void OnSubscription(TtsEnabledEvent message, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (session.Status is not (SessionStatus.Connected or SessionStatus.InGame))
            return;

        if (!_listeners.TryGetValue(session, out var listener))
            _listeners.Add(session, listener = new Listener());

        listener.Enabled = message.Enabled;
        if (!listener.Enabled)
            listener.Pending.Clear();
    }

    private void OnPreview(TtsPreviewEvent message, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!_config.GetCVar(TtsCVars.Enabled) || session.Status != SessionStatus.InGame ||
            !_listeners.TryGetValue(session, out var listener) || !listener.Enabled ||
            listener.Pending.Count >= MaxPending || _timing.RealTime < listener.NextPreview ||
            message.VoiceId is not { Length: > 0 and <= 128 } ||
            !ProtoMan.TryIndex<TtsVoicePrototype>(message.VoiceId, out var voice))
            return;

        listener.NextPreview = _timing.RealTime + PreviewCooldown;
        var audio = _synthesis.SynthesizeAsync(voice.Speaker, Loc.GetString("ws-tts-preview-sample"));
        listener.Pending.Enqueue(new Delivery(audio, session.AttachedEntity, null, TtsChannel.Preview));
    }

    /// <summary>
    /// Each recipient may hear the same utterance via a local whisper, a headset and an
    /// intrinsic receiver. Keep the first route and share synthesis only within a group
    /// hearing the same final text. Chat and radio must group by language comprehension
    /// before calling this method, including when a radio relays another entity's voice.
    /// </summary>
    public void Speak(EntityUid? source, string text, TtsChannel channel, IEnumerable<ICommonSession> recipients)
    {
        if (!_config.GetCVar(TtsCVars.Enabled) || channel == TtsChannel.Preview ||
            string.IsNullOrWhiteSpace(text) || text.Length > 512 ||
            source is { } uid && TerminatingOrDeleted(uid))
            return;

        if (channel is TtsChannel.Local or TtsChannel.Whisper &&
            (source == null || !HasComp<TtsVoiceComponent>(source) && !HasComp<ActorComponent>(source)))
            return;

        ResetTick();
        Task<byte[]?>? audio = null;
        foreach (var session in recipients)
        {
            if (session.Status != SessionStatus.InGame ||
                !_listeners.TryGetValue(session, out var listener) || !listener.Enabled ||
                listener.Pending.Count >= MaxPending || _queued.Contains((source, text, session)))
                continue;

            if (audio == null)
            {
                if (GetSpeaker(source, channel) is not { } speaker)
                    return;
                audio = _synthesis.SynthesizeAsync(speaker, text);
                // Keep the normal speech sound when the provider is unavailable or saturated.
                if (audio.IsCompletedSuccessfully && audio.GetAwaiter().GetResult() == null)
                    return;
            }

            _queued.Add((source, text, session));
            listener.Pending.Enqueue(new Delivery(audio, session.AttachedEntity, source, channel));
        }
    }

    public bool QueuedThisTick(EntityUid source, string text, ICommonSession listener)
    {
        return _queuedTick == _timing.CurTick && _queued.Contains((source, text, listener));
    }

    private void ResetTick()
    {
        if (_queuedTick == _timing.CurTick)
            return;

        _queuedTick = _timing.CurTick;
        _queued.Clear();
    }

    private string? GetSpeaker(EntityUid? source, TtsChannel channel)
    {
        if (channel == TtsChannel.Announcement)
            return ResolveSpeaker(_config.GetCVar(TtsCVars.AnnouncementVoice));

        if (source is { } uid)
        {
            // Resolve the disguise when speaking, before waiting for synthesis.
            // An unconfigured mask must never fall back to the character's own voice.
            if (ActiveMask(uid) is { } mask)
            {
                if (mask != uid && TryComp<TtsVoiceComponent>(mask, out var disguise) &&
                    ResolveSpeaker(disguise.VoiceId) is { } maskedSpeaker)
                    return maskedSpeaker;

                return ResolveSpeaker(_config.GetCVar(TtsCVars.MaskVoice));
            }

            if (TryComp<TtsVoiceComponent>(uid, out var voice) && ResolveSpeaker(voice.VoiceId) is { } speaker)
                return speaker;
        }

        return ResolveSpeaker(_config.GetCVar(TtsCVars.DefaultVoice));
    }

    private string? ResolveSpeaker(string? id)
    {
        return !string.IsNullOrWhiteSpace(id) && ProtoMan.TryIndex<TtsVoicePrototype>(id, out var voice)
            ? voice.Speaker
            : null;
    }

    private EntityUid? ActiveMask(EntityUid source)
    {
        if (IsActiveMask(source) || TryComp<VoiceOverrideComponent>(source, out var voice) && voice.Enabled)
            return source;

        var slots = _inventory.GetSlotEnumerator(source, SlotFlags.WITHOUT_POCKET);
        while (slots.NextItem(out var item))
        {
            if (IsActiveMask(item))
                return item;
        }

        if (_containers.TryGetContainer(source, ImplanterComponent.ImplantSlotId, out var implants))
        {
            foreach (var implant in implants.ContainedEntities)
            {
                if (IsActiveMask(implant))
                    return implant;
            }
        }

        return null;
    }

    private bool IsActiveMask(EntityUid uid) => TryComp<VoiceMaskComponent>(uid, out var mask) && mask.Active;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        ResetTick();
        foreach (var (session, listener) in _listeners)
        {
            // Drain in speech order even when a cache hit overtakes an HTTP request.
            while (listener.Pending.TryPeek(out var next) && next.Audio.IsCompleted)
            {
                listener.Pending.Dequeue();
                if (!next.Audio.IsCompletedSuccessfully || session.Status != SessionStatus.InGame ||
                    next.Body != session.AttachedEntity || next.Source is { } uid && TerminatingOrDeleted(uid))
                    continue;

                if (next.Audio.GetAwaiter().GetResult() is not { Length: > 0 and <= TtsAudioEvent.MaxBytes } audio)
                    continue;

                NetEntity? origin = next.Channel is TtsChannel.Local or TtsChannel.Whisper
                    ? GetNetEntity(next.Source)
                    : null;
                RaiseNetworkEvent(new TtsAudioEvent(audio, origin, next.Channel), session);
            }
        }
    }
}
