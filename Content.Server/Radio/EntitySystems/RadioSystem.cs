using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.Power.Components;
using Content.Server.Workstation.Languages;
using Content.Server.Workstation.Tts;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Content.Shared.Radio.EntitySystems;
using Content.Shared.Speech;
using Content.Shared.Workstation.Tts;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Replays;
using Robust.Shared.Utility;

namespace Content.Server.Radio.EntitySystems;

/// <inheritdoc/>
public sealed partial class RadioSystem : SharedRadioSystem
{
    [Dependency] private INetManager _netMan = default!;
    [Dependency] private IReplayRecordingManager _replay = default!;
    [Dependency] private IAdminLogManager _adminLogger = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IConfigurationManager _configuration = default!;
    [Dependency] private TtsSystem _tts = default!;
    [Dependency] private WorkstationLanguageSystem _languages = default!;
    [Dependency] private EntityQuery<TelecomExemptComponent> _exemptQuery = default!;

    // set used to prevent radio feedback loops.
    private readonly HashSet<string> _messages = new();

    // Radio speakers synchronously relay to whisper chat. Share the same two audiences
    // across speakers, headsets and intrinsic receivers, even when TTS is disabled.
    private (EntityUid Receiver, string? Language, string Spoken, MsgChatMessage? Rendered,
        HashSet<ICommonSession>? Listeners, HashSet<ICommonSession>? RenderedListeners)? _reception;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<IntrinsicRadioReceiverComponent, RadioReceiveEvent>(OnIntrinsicReceive);
        SubscribeLocalEvent<IntrinsicRadioTransmitterComponent, EntitySpokeEvent>(OnIntrinsicSpeak);
    }

    private void OnIntrinsicSpeak(EntityUid uid, IntrinsicRadioTransmitterComponent component, EntitySpokeEvent args)
    {
        if (args.Channel != null && component.Channels.Contains(args.Channel.ID))
        {
            SendRadioMessage(uid, args.Message, args.Channel, uid, language: args.Language);
            args.Channel = null; // prevent duplicate messages from other listeners.
        }
    }

    private void OnIntrinsicReceive(EntityUid uid, IntrinsicRadioReceiverComponent component, ref RadioReceiveEvent args)
    {
        if (TryComp(uid, out ActorComponent? actor))
            DeliverRadioMessage(args.ChatMsg, actor.PlayerSession);
    }

    internal void DeliverRadioMessage(MsgChatMessage message, ICommonSession listener)
    {
        if (_reception is { Language: { } language, Rendered: { } rendered } current &&
            (listener.AttachedEntity is not { Valid: true } body || !_languages.Understands(body, language)))
        {
            _netMan.ServerSendMessage(rendered, listener.Channel);
            current.RenderedListeners?.Add(listener);
            return;
        }

        _netMan.ServerSendMessage(message, listener.Channel);
        _reception?.Listeners?.Add(listener);
    }

    internal string? GetRelayLanguage(EntityUid source)
    {
        return _reception is { } current && current.Receiver == source && HasComp<RadioSpeakerComponent>(source)
            ? current.Language
            : null;
    }

    internal bool TryCollectRelayListeners(EntityUid source, string message, IEnumerable<ICommonSession> listeners)
    {
        if (_reception is not { } current || current.Receiver != source || !HasComp<RadioSpeakerComponent>(source))
            return false;

        // A transformed whisper must never authorize playback of the original transmission.
        if (current.Spoken == message)
            current.Listeners?.UnionWith(listeners);
        else if (current.Rendered?.Message.Message == message)
            current.RenderedListeners?.UnionWith(listeners);
        return true;
    }

    /// <inheritdoc/>
    public override void SendRadioMessage(EntityUid messageSource, string message, RadioChannelPrototype channel,
        EntityUid radioSource, bool escapeMarkup = true, string? language = null)
    {
        // TODO if radios ever garble / modify messages, feedback-prevention needs to be handled better than this.
        if (!_messages.Add(message))
            return;

        var evt = new TransformSpeakerNameEvent(messageSource, MetaData(messageSource).EntityName);
        RaiseLocalEvent(messageSource, evt);

        var name = evt.VoiceName;
        name = _chat.ChatNameLinks ? $"[textlink=\"{FormattedMessage.EscapeStringParameter(name)}\" entity=\"{GetNetEntity(messageSource)}\" color=\"{channel.Color.ToHex()}\"]" : FormattedMessage.EscapeText(name);

        SpeechVerbPrototype speech;
        if (evt.SpeechVerb != null && ProtoMan.Resolve(evt.SpeechVerb, out var evntProto))
            speech = evntProto;
        else
            speech = _chat.GetSpeechVerb(messageSource, message);

        var verb = Loc.GetString(_random.Pick(speech.SpeechVerbStrings));
        string Wrap(string content) => Loc.GetString(speech.Bold ? "chat-radio-message-wrap-bold" : "chat-radio-message-wrap",
            ("color", channel.Color),
            ("fontType", speech.FontId),
            ("fontSize", speech.FontSize),
            ("verb", verb),
            ("channel", $"\\[{channel.LocalizedName}\\]"),
            ("name", name),
            ("message", content));

        // most radios are relayed to chat, so lets parse the chat message beforehand
        var chat = new ChatMessage(
            ChatChannel.Radio,
            message,
            Wrap(escapeMarkup ? FormattedMessage.EscapeText(message) : message),
            NetEntity.Invalid,
            null);
        var chatMsg = new MsgChatMessage { Message = chat };

        var sendAttemptEv = new RadioSendAttemptEvent(channel, radioSource);
        RaiseLocalEvent(ref sendAttemptEv);
        RaiseLocalEvent(radioSource, ref sendAttemptEv);
        var canSend = !sendAttemptEv.Cancelled;

        var sourceMapId = Transform(radioSource).MapID;
        var hasActiveServer = HasActiveServer(sourceMapId, channel.ID);
        var sourceServerExempt = _exemptQuery.HasComp(radioSource);

        HashSet<ICommonSession>? listeners = canSend && _configuration.GetCVar(TtsCVars.Enabled) ? new() : null;
        language ??= _languages.GetLanguage(messageSource);
        var ev = new RadioReceiveEvent(message, messageSource, channel, radioSource, chatMsg, language);
        var spoken = escapeMarkup || (listeners == null && language == null)
            ? message
            : FormattedMessage.RemoveMarkupPermissive(message);
        MsgChatMessage? rendered = null;
        HashSet<ICommonSession>? renderedListeners = null;
        if (canSend && language != null)
        {
            var text = _languages.Render(spoken, language);
            rendered = new MsgChatMessage
            {
                Message = new ChatMessage(ChatChannel.Radio, text, Wrap(FormattedMessage.EscapeText(text)), NetEntity.Invalid, null),
            };
            if (listeners != null)
                renderedListeners = new();
        }

        var radioQuery = EntityQueryEnumerator<ActiveRadioComponent, TransformComponent>();
        while (canSend && radioQuery.MoveNext(out var receiver, out var radio, out var transform))
        {
            if (!radio.ReceiveAllChannels)
            {
                if (!radio.Channels.Contains(channel.ID) || (TryComp<IntercomComponent>(receiver, out var intercom) &&
                                                             !intercom.SupportedChannels.Contains(channel.ID)))
                    continue;
            }

            if (!channel.LongRange && transform.MapID != sourceMapId && !radio.GlobalReceive)
                continue;

            // don't need telecom server for long range channels or handheld radios and intercoms
            var needServer = !channel.LongRange && !sourceServerExempt;
            if (needServer && !hasActiveServer)
                continue;

            // check if message can be sent to specific receiver
            var attemptEv = new RadioReceiveAttemptEvent(channel, radioSource, receiver);
            RaiseLocalEvent(ref attemptEv);
            RaiseLocalEvent(receiver, ref attemptEv);
            if (attemptEv.Cancelled)
                continue;

            // A receive handler can synchronously initiate another transmission.
            var previous = _reception;
            _reception = (receiver, language, spoken, rendered, listeners, renderedListeners);
            try
            {
                RaiseLocalEvent(receiver, ref ev);
            }
            finally
            {
                _reception = previous;
            }
        }

        if (name != Name(messageSource))
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Radio message from {ToPrettyString(messageSource):user} as {name} on {channel.LocalizedName}: {message}");
        else
            _adminLogger.Add(LogType.Chat, LogImpact.Low, $"Radio message from {ToPrettyString(messageSource):user} on {channel.LocalizedName}: {message}");

        _replay.RecordServerMessage(chat);
        _messages.Remove(message);

        if (listeners is { Count: > 0 })
            _tts.Speak(messageSource, spoken, TtsChannel.Radio, listeners);
        if (rendered != null && renderedListeners is { Count: > 0 })
            _tts.Speak(messageSource, rendered.Message.Message, TtsChannel.Radio, renderedListeners);
    }

    /// <inheritdoc cref="TelecomServerComponent"/>
    private bool HasActiveServer(MapId mapId, string channelId)
    {
        var servers = EntityQuery<TelecomServerComponent, EncryptionKeyHolderComponent, ApcPowerReceiverComponent, TransformComponent>();
        foreach (var (_, keys, power, transform) in servers)
        {
            if (transform.MapID == mapId &&
                power.Powered &&
                keys.Channels.Contains(channelId))
            {
                return true;
            }
        }
        return false;
    }
}
