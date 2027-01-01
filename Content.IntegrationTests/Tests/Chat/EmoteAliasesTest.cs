#nullable enable
using System.Linq;
using Content.IntegrationTests.Tests.Helpers;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Chat;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Chat;

public sealed class EmoteAliasesTest : InteractionTest
{
    private sealed class EmoteListenerSystem : TestListenerSystem<EmoteEvent>;

    protected override string PlayerPrototype => "MobVulpkanin";
    private static readonly EntProtoId Human = "MobHuman";

    [Test]
    public async Task RussianTriggersRespectSpeciesAndWholeMessage()
    {
        await SpawnTarget(Human);
        await Server.WaitAssertion(() =>
        {
            var chat = SEntMan.System<SharedChatSystem>();
            var human = STarget.Value;
            SEntMan.EnsureComponent<TestListenerComponent>(SPlayer);
            SEntMan.EnsureComponent<TestListenerComponent>(human);

            void TypeEmote(string text) =>
                chat.TrySendInGameICMessage(SPlayer, text, InGameICChatType.Emote, ChatTransmitRange.Normal, hideLog: true);

            TypeEmote("ГАВ!!!");
            TypeEmote("скулит...");
            TypeEmote("завывает");
            TypeEmote("рычит");
            TypeEmote("barks");
            TypeEmote("лает в сторону шлюза");
            Assert.That(GetEvents<EmoteEvent>(SPlayer).Select(ev => ev.Emote.ID),
                Is.EqualTo(new[] { "Bark", "Whine", "Howl", "Growl", "Bark" }));

            chat.TrySendInGameICMessage(human, "гав", InGameICChatType.Emote, ChatTransmitRange.Normal, hideLog: true);
            chat.TrySendInGameICMessage(human, "хлопает один раз", InGameICChatType.Emote, ChatTransmitRange.Normal, hideLog: true);
            Assert.That(GetEvents<EmoteEvent>(human).Select(ev => ev.Emote.ID),
                Is.EqualTo(new[] { "ClapSingle" }));
        });
    }
}
