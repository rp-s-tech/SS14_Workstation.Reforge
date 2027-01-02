#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Radio.EntitySystems;
using Content.Server.Workstation.Languages;
using Content.Server.Workstation.Tts;
using Content.Shared.Chat;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Content.Shared.VoiceMask;
using Content.Shared.Workstation.Tts;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Map;
using static Content.IntegrationTests.Tests.Workstation.TtsTestProvider;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class TtsTest : GameTest
{
    [Test]
    public async Task VoiceCatalog()
    {
        await Client.WaitAssertion(() =>
        {
            var loc = Client.ResolveDependency<ILocalizationManager>();
            var voices = CProtoMan.EnumeratePrototypes<TtsVoicePrototype>().ToArray();
            Assert.That(voices.Length, Is.GreaterThanOrEqualTo(237));
            foreach (var voice in voices)
            {
                Assert.That(voice.Speaker, Is.Not.Empty, voice.ID);
                Assert.That(loc.HasString(voice.Name), Is.True, voice.Name);
                Assert.That(SProtoMan.Index<TtsVoicePrototype>(voice.ID).Speaker, Is.EqualTo(voice.Speaker));
            }

            foreach (var id in new[] { "johnny", "adjutant", "gman", "dbkn2", "villager" })
                Assert.That(CProtoMan.Index<TtsVoicePrototype>(id).Speaker, Is.EqualTo(id));
        });
    }

    [Test]
    public async Task ProviderContractAndCache()
    {
        var audio = ReadAudio(Server.ResolveDependency<IResourceManager>());
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new Provider(audio) { Gate = gate.Task };
        using var client = CreateClient(provider);

        const string text = "Проверка <break/> & связь";
        var first = client.SynthesizeAsync("johnny", text);
        var second = client.SynthesizeAsync("johnny", text);
        gate.SetResult();
        Assert.That(await first, Is.EqualTo(audio));
        Assert.That(await second, Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(1), "Concurrent requests must share synthesis.");
        Assert.That(provider.Method, Is.EqualTo(HttpMethod.Post));
        Assert.That(provider.Uri, Is.EqualTo(Endpoint));
        var json = provider.Body;
        Assert.That(json.GetProperty("speaker").GetString(), Is.EqualTo("johnny"));
        Assert.That(json.GetProperty("api_token").GetString(), Is.EqualTo("test-only"));
        Assert.That(json.GetProperty("format").GetString(), Is.EqualTo("ogg"));
        Assert.That(json.GetProperty("sample_rate").GetInt32(), Is.EqualTo(24000));
        Assert.That(json.GetProperty("ssml").GetBoolean(), Is.True);
        Assert.That(json.GetProperty("text").GetString(),
            Is.EqualTo("<speak>Проверка &lt;break/&gt; &amp; связь</speak>"));

        Assert.That(await client.SynthesizeAsync("johnny", text), Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(1));
        Assert.That(await client.SynthesizeAsync("adjutant", text), Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(2), "The speaker is part of the cache key.");
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(3), "A one-entry cache must evict the earlier response.");
    }

    [TestCase(22050)]
    [TestCase(44100)]
    public async Task NttsContract(int sampleRate)
    {
        var audio = ReadAudio(Server.ResolveDependency<IResourceManager>());
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(audio.AsSpan(40), sampleRate);
        var provider = new Provider(audio);
        using var client = new TtsSynthesisClient(Endpoint, "test-only", 5, 2, provider, ntts: true);
        const string text = "Проверка? & + #";
        Assert.That(await client.SynthesizeAsync("johnny", new string('я', 501)), Is.Null);
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.EqualTo(audio));
        Assert.That(provider.Method, Is.EqualTo(HttpMethod.Get));
        Assert.That(provider.Auth, Is.EqualTo("Bearer test-only"));
        Assert.That(provider.Uri!.Query, Is.EqualTo($"?speaker=johnny&text={Uri.EscapeDataString(text)}&ext=ogg"));
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.EqualTo(audio));
        var pending = client.SynthesizeAsync("johnny", new string('я', 500));
        Assert.That(provider.Requests, Is.EqualTo(1));
        Assert.That(await pending, Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(2));
    }

    [Test]
    public void ValidateProviderAudioBeforePlayback()
    {
        var mono = ReadAudio(Server.ResolveDependency<IResourceManager>());
        Assert.That(TtsAudioValidator.IsValid(mono), Is.True);
        Assert.That(TtsAudioValidator.IsValid(mono[..^1]), Is.False);
        Assert.That(TtsAudioValidator.IsValid([.. mono, .. mono]), Is.False);

        // The channel count and sample rate follow the Vorbis version in the identification packet.
        var invalid = mono.ToArray();
        invalid[39] = 2;
        Assert.That(TtsAudioValidator.IsValid(invalid), Is.False);
        invalid[39] = 1;
        invalid[40] = 0;
        Assert.That(TtsAudioValidator.IsValid(invalid), Is.False);
    }

    [Test]
    public async Task BusyProviderBoundsRequestsAndReleasesSlotsOnTimeout()
    {
        var audio = ReadAudio(Server.ResolveDependency<IResourceManager>());
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new Provider(audio) { Gate = gate.Task };
        using var client = new TtsSynthesisClient(Endpoint, "test-only", 1, 0, provider);
        var pending = Enumerable.Range(0, 32).Select(i => client.SynthesizeAsync("johnny", $"Фраза {i}")).ToArray();
        var overflow = client.SynthesizeAsync("johnny", "Лишняя фраза");
        Assert.That(overflow.IsCompletedSuccessfully, Is.True);
        Assert.That(await overflow, Is.Null);
        Assert.That(provider.Requests, Is.EqualTo(4));
        var timedOut = await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(timedOut.All(clip => clip == null), Is.True);
        gate.SetResult();
        Assert.That(await client.SynthesizeAsync("johnny", "Фраза 0"), Is.EqualTo(audio));
    }

    [Test]
    public async Task FailedResponsesAreNotCached()
    {
        var audio = ReadAudio(Server.ResolveDependency<IResourceManager>());
        var provider = new Provider(audio);
        using var client = CreateClient(provider);
        const string text = "Связь восстановлена";
        Assert.That(await client.SynthesizeAsync("johnny", "  "), Is.Null);
        Assert.That(provider.Requests, Is.Zero);

        provider.Status = HttpStatusCode.ServiceUnavailable;
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.Null);
        provider.Status = HttpStatusCode.OK;
        provider.Audio = "OggS"u8.ToArray();
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.Null);
        provider.Audio = audio;
        Assert.That(await client.SynthesizeAsync("johnny", text), Is.EqualTo(audio));
        Assert.That(provider.Requests, Is.EqualTo(3));
    }
}

public sealed class TtsDeliveryTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [TestCase(TtsChannel.Local)]
    [TestCase(TtsChannel.Whisper)]
    [TestCase(TtsChannel.Radio)]
    public async Task UnknownLanguageDoesNotReuseClearAudio(TtsChannel channel)
    {
        const string text = "Код двери.";
        const string language = "Reptilian";
        var session = ServerSession!;
        var provider = new Provider(ReadAudio(Server.ResolveDependency<IResourceManager>()));
        var synthesis = Server.System<TtsSynthesisSystem>();
        var hub = Server.System<TtsSystem>();
        var languages = Server.System<WorkstationLanguageSystem>();
        var chat = Server.System<SharedChatSystem>();
        var radio = Server.System<RadioSystem>();
        ProtoId<RadioChannelPrototype> channelId = "CentCom";
        EntityUid speaker = default;

        void Send()
        {
            if (channel == TtsChannel.Radio)
            {
                radio.SendRadioMessage(speaker, text, SProtoMan.Index(channelId), speaker);
                return;
            }

            var type = channel == TtsChannel.Local ? InGameICChatType.Speak : InGameICChatType.Whisper;
            chat.TrySendInGameICMessage(speaker, text, type, ChatTransmitRange.Normal, hideLog: true);
        }

        await OverrideCVar(Side.Server, WorkstationLanguageCVars.Enabled, true);
        await OverrideCVar(Side.Server, TtsCVars.Endpoint, Endpoint.AbsoluteUri);
        await OverrideCVar(Side.Server, TtsCVars.Enabled, true);
        await Server.WaitPost(() => synthesis.SetClient(CreateClient(provider)));
        try
        {
            await Client.WaitPost(() => CEntMan.EntityNetManager.SendSystemNetworkMessage(new TtsEnabledEvent(true)));
            await RunTicksSync(5);
            await Server.WaitAssertion(() =>
            {
                speaker = SEntMan.SpawnAtPosition("MobReptilian", SEntMan.GetCoordinates(TargetCoords));
                SEntMan.EnsureComponent<TtsVoiceComponent>(speaker).VoiceId = "villager";
                if (channel == TtsChannel.Radio)
                {
                    SEntMan.EnsureComponent<ActiveRadioComponent>(SPlayer).Channels.Add(channelId);
                    SEntMan.EnsureComponent<IntrinsicRadioReceiverComponent>(SPlayer);
                }

                // Prime the cache with the exact same speaker and phrase in Common.
                languages.TrySetLanguage(speaker, null);
                Assert.That(languages.GetLanguage(speaker), Is.Null);
                Send();
                Assert.That(hub.QueuedThisTick(speaker, text, session), Is.True);
            });
            await RunTicksSync(5);
            Assert.That(provider.Requests, Is.EqualTo(1));
            Assert.That(provider.Body.GetProperty("text").GetString(), Is.EqualTo($"<speak>{text}</speak>"));

            await Server.WaitAssertion(() =>
            {
                Assert.That(languages.TrySetLanguage(speaker, language), Is.True);
                Assert.That(languages.Understands(SPlayer, language), Is.False);
                var rendered = languages.Render(text, language);
                Assert.That(rendered, Is.Not.EqualTo(text));
                Send();
                Assert.That(hub.QueuedThisTick(speaker, text, session), Is.False);
                Assert.That(hub.QueuedThisTick(speaker, rendered, session), Is.True);
                Assert.That(provider.Requests, Is.EqualTo(2));
                Assert.That(provider.Body.GetProperty("text").GetString(), Is.EqualTo($"<speak>{rendered}</speak>"));
            });
        }
        finally
        {
            await Server.WaitPost(() => synthesis.SetClient(null));
        }
    }

    [Test]
    public async Task PreviewAndRecipientDelivery()
    {
        var audio = ReadAudio(Server.ResolveDependency<IResourceManager>());
        var provider = new Provider(audio);
        var received = new List<TtsAudioEvent>();
        var session = ServerSession!;
        var synthesis = Server.System<TtsSynthesisSystem>();
        var hub = Server.System<TtsSystem>();
        var net = CEntMan.EntityNetManager;

        void OnMessage(object? sender, object message)
        {
            if (message is TtsAudioEvent ev)
                received.Add(ev);
        }

        async Task Listen(bool enabled)
        {
            await Client.WaitPost(() => net.SendSystemNetworkMessage(new TtsEnabledEvent(enabled)));
            await RunTicksSync(5);
        }

        async Task WaitForPackets(int count)
        {
            for (var i = 0; i < 50 && received.Count < count; i++)
                await RunTicksSync(2);
            Assert.That(received, Has.Count.EqualTo(count));
        }

        await Server.WaitPost(() =>
        {
            var cfg = Server.ResolveDependency<IConfigurationManager>();
            cfg.SetCVar(TtsCVars.Endpoint, Endpoint.AbsoluteUri);
            cfg.SetCVar(TtsCVars.Enabled, true);
            synthesis.SetClient(CreateClient(provider));
        });
        net.ReceivedSystemMessage += OnMessage;
        try
        {
            await Listen(true);
            await Server.WaitPost(() => hub.Speak(null, "Без слушателей", TtsChannel.Announcement, []));
            await RunTicksSync(5);
            Assert.That(provider.Requests, Is.Zero);

            await Client.WaitPost(() => net.SendSystemNetworkMessage(new TtsPreviewEvent("johnny")));
            await WaitForPackets(1);
            Assert.That(provider.Body.GetProperty("speaker").GetString(), Is.EqualTo("johnny"));
            Assert.That(received[0].Channel, Is.EqualTo(TtsChannel.Preview));
            Assert.That(received[0].Source, Is.Null);
            Assert.That(received[0].Audio, Is.EqualTo(audio));

            await Server.WaitPost(() =>
                hub.Speak(null, "Тест связи", TtsChannel.Announcement, [session, session]));
            await WaitForPackets(2);
            Assert.That(provider.Body.GetProperty("speaker").GetString(), Is.EqualTo("adjutant"));
            Assert.That(received[1].Channel, Is.EqualTo(TtsChannel.Announcement));
            Assert.That(received[1].Source, Is.Null);

            var chat = Server.System<SharedChatSystem>();
            await Server.WaitPost(() =>
            {
                var near = SEntMan.SpawnAtPosition("MobHuman", SEntMan.GetCoordinates(TargetCoords));
                var farCoords = new NetCoordinates(PlayerCoords.NetEntity, PlayerCoords.X + 3, PlayerCoords.Y);
                var far = SEntMan.SpawnAtPosition("MobHuman", SEntMan.GetCoordinates(farCoords));
                SEntMan.EnsureComponent<TtsVoiceComponent>(near).VoiceId = "villager";
                SEntMan.EnsureComponent<TtsVoiceComponent>(far).VoiceId = "villager";
                chat.TrySendInGameICMessage(far, "Шёпот вдали", InGameICChatType.Whisper, ChatTransmitRange.Normal, hideLog: true);
                chat.TrySendInGameICMessage(near, "Скрытый текст", InGameICChatType.Speak, ChatTransmitRange.HideChat, hideLog: true);
                chat.TrySendInGameICMessage(near, "Шёпот рядом", InGameICChatType.Whisper, ChatTransmitRange.Normal, hideLog: true);
                chat.TrySendInGameICMessage(near, "Речь рядом", InGameICChatType.Speak, ChatTransmitRange.Normal, hideLog: true);
            });
            await WaitForPackets(4);
            Assert.That(received[2].Channel, Is.EqualTo(TtsChannel.Whisper));
            Assert.That(received[3].Channel, Is.EqualTo(TtsChannel.Local));
            Assert.That(received[2].Source, Is.Not.Null);
            Assert.That(received[3].Source, Is.EqualTo(received[2].Source));
            Assert.That(provider.Body.GetProperty("speaker").GetString(), Is.EqualTo("villager"));
            Assert.That(provider.Requests, Is.EqualTo(4));

            await Server.WaitPost(() =>
            {
                SEntMan.EnsureComponent<TtsVoiceComponent>(SPlayer).VoiceId = "johnny";
                SEntMan.EnsureComponent<VoiceMaskComponent>(SPlayer).Active = true;
                hub.Speak(SPlayer, "Под маской", TtsChannel.Local, [session]);
                hub.Speak(SPlayer, "Под маской", TtsChannel.Radio, [session]);
            });
            await WaitForPackets(5);
            Assert.That(provider.Body.GetProperty("speaker").GetString(), Is.EqualTo("gman"));
            Assert.That(received[4].Channel, Is.EqualTo(TtsChannel.Local));
            Assert.That(received[4].Source, Is.EqualTo(Player));

            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            provider.Gate = gate.Task;
            await Server.WaitPost(() => hub.Speak(null, "Ждём ответ", TtsChannel.Radio, [session]));
            Assert.That(provider.Requests, Is.EqualTo(6));
            await Listen(false);
            gate.SetResult();
            // Wait for the same in-flight request without starting a second one.
            Assert.That(await synthesis.SynthesizeAsync("johnny", "Ждём ответ"), Is.EqualTo(audio));
            await Server.WaitPost(() => hub.Speak(null, "Отключено", TtsChannel.Radio, [session]));
            await RunTicksSync(10);
            Assert.That(provider.Requests, Is.EqualTo(6));
            Assert.That(received, Has.Count.EqualTo(5));

            await Listen(true);
            await Server.WaitAssertion(() =>
            {
                var transmitter = SEntMan.SpawnAtPosition("MobHuman", SEntMan.GetCoordinates(TargetCoords));
                SEntMan.EnsureComponent<TtsVoiceComponent>(transmitter).VoiceId = "villager";
                var receiver = SEntMan.EnsureComponent<ActiveRadioComponent>(SPlayer);
                SEntMan.EnsureComponent<IntrinsicRadioReceiverComponent>(SPlayer);
                var radio = Server.System<RadioSystem>();
                ProtoId<RadioChannelPrototype> channelId = "CentCom";
                var channel = SProtoMan.Index(channelId);
                radio.SendRadioMessage(transmitter, "Чужой канал", channel, transmitter);
                Assert.That(provider.Requests, Is.EqualTo(6));
                receiver.Channels.Add(channel.ID);
                radio.SendRadioMessage(transmitter, "На связи Центральное командование", channel, transmitter);
            });
            await WaitForPackets(6);
            Assert.That(received[5].Channel, Is.EqualTo(TtsChannel.Radio));
            Assert.That(received[5].Source, Is.Null);
            Assert.That(provider.Requests, Is.EqualTo(7));
            Assert.That(provider.Body.GetProperty("speaker").GetString(), Is.EqualTo("villager"));
        }
        finally
        {
            net.ReceivedSystemMessage -= OnMessage;
            await Server.WaitPost(() => synthesis.SetClient(null));
            await OverrideCVar(Side.Server, TtsCVars.Enabled, false);
        }
    }
}

internal static class TtsTestProvider
{
    // A real mono 24 kHz Vorbis clip exercises the same validation as provider output.
    internal static byte[] ReadAudio(IResourceManager resources)
    {
        using var input = resources.ContentFileRead("/Audio/Voice/Human/female_cough_1.ogg");
        using var data = new MemoryStream();
        input.CopyTo(data);
        return data.ToArray();
    }

    internal static readonly Uri Endpoint = new("https://tts.invalid/synthesize");

    internal static TtsSynthesisClient CreateClient(Provider provider) =>
        new(Endpoint, "test-only", 5, 1, provider);

    // No listener or live service. Only the HTTP transport is replaced.
    internal sealed class Provider(byte[] audio) : HttpMessageHandler
    {
        public int Requests;
        public byte[] Audio = audio;
        public HttpStatusCode Status = HttpStatusCode.OK;
        public Task Gate = Task.CompletedTask;
        public HttpMethod? Method;
        public Uri? Uri;
        public string? Auth;
        public JsonElement Body;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Interlocked.Increment(ref Requests);
            Method = request.Method;
            Uri = request.RequestUri;
            if (Method == HttpMethod.Get)
            {
                Auth = request.Headers.Authorization?.ToString();
                return new HttpResponseMessage(Status) { Content = new ByteArrayContent(Audio) };
            }
            Body = JsonSerializer.Deserialize<JsonElement>(
                await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
            await Gate.WaitAsync(token).ConfigureAwait(false);
            var body = JsonSerializer.Serialize(new { results = new[] { new { audio = Audio } } });
            return new HttpResponseMessage(Status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
