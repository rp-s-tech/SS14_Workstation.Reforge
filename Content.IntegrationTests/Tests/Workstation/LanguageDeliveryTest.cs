#nullable enable
using System.Linq;
using Content.Client.UserInterface.Systems.Chat;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Radio.EntitySystems;
using Content.Server.Workstation.Languages;
using Content.Shared.Chat;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Robust.Client.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

[TestFixture("MobHuman", false)]
[TestFixture("MobReptilian", true)]
public sealed class LanguageDeliveryTest(string listener, bool understands) : InteractionTest
{
    protected override string PlayerPrototype => listener;

    [Test]
    public async Task LocalWhisperAndRadioFollowSpeakerLanguage()
    {
        const string native = "Reptilian";
        const string text = "Код двери.";
        await OverrideCVar(Side.Server, WorkstationLanguageCVars.Enabled, true);
        var languages = Server.System<WorkstationLanguageSystem>();
        var chat = Server.System<SharedChatSystem>();
        var radio = Server.System<RadioSystem>();
        var ui = Client.ResolveDependency<IUserInterfaceManager>();
        EntityUid speaker = default;
        var rendered = string.Empty;

        await Server.WaitAssertion(() =>
        {
            speaker = SEntMan.SpawnAtPosition("MobReptilian", SEntMan.GetCoordinates(TargetCoords));
            SEntMan.EnsureComponent<ActiveRadioComponent>(SPlayer).Channels.Add("CentCom");
            SEntMan.EnsureComponent<IntrinsicRadioReceiverComponent>(SPlayer);
            Assert.That(languages.Understands(SPlayer, native), Is.EqualTo(understands));
            rendered = languages.Render(text, native);
            Assert.That(rendered, Is.Not.EqualTo(text));
        });
        await RunTicksSync(5);

        await CheckDelivery(native, understands ? text : rendered);
        await CheckDelivery(null, text);

        async Task CheckDelivery(string? language, string expected)
        {
            // Read only new entries from the actual receiving client, including duplicate deliveries.
            var start = 0;
            await Client.WaitPost(() => start = ui.GetUIController<ChatUIController>().History.Count);
            await Server.WaitAssertion(() =>
            {
                Assert.That(languages.TrySetLanguage(speaker, language), Is.True);
                chat.TrySendInGameICMessage(speaker, text, InGameICChatType.Speak, ChatTransmitRange.Normal, hideLog: true);
                chat.TrySendInGameICMessage(speaker, text, InGameICChatType.Whisper, ChatTransmitRange.Normal, hideLog: true);
                ProtoId<RadioChannelPrototype> channel = "CentCom";
                radio.SendRadioMessage(speaker, text, SProtoMan.Index(channel), speaker);
            });
            await RunTicksSync(5);
            await Client.WaitAssertion(() =>
            {
                var history = ui.GetUIController<ChatUIController>().History.Skip(start);
                foreach (var channel in new[] { ChatChannel.Local, ChatChannel.Whisper, ChatChannel.Radio })
                {
                    var received = history.Select(entry => entry.Msg).Where(msg => msg.Channel == channel).ToArray();
                    Assert.That(received, Has.Length.EqualTo(1), $"{listener} / {channel}");
                    Assert.That(received[0].Message, Is.EqualTo(expected), $"{listener} / {channel}");
                    Assert.That(received[0].WrappedMessage, Does.Contain(expected), $"{listener} / {channel}");
                    if (expected != text)
                        Assert.That(received[0].WrappedMessage, Does.Not.Contain(text), $"{listener} / {channel}");
                }
            });
        }
    }
}
