#nullable enable
using System.Linq;
using Content.IntegrationTests.Tests.Helpers;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Chat;
using Content.Shared.Speech;
using Content.Shared.Speech.Components;
using Content.Shared.Speech.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class LanguageWhisperRangeTest : InteractionTest
{
    private sealed class SpeechListenerSystem : TestListenerSystem<ListenEvent>;

    [Test]
    public async Task MicrophonesRespectWhisperAndDeviceRanges()
    {
        await Server.WaitAssertion(() =>
        {
            EntityUid Microphone(float offset, float range = SharedChatSystem.VoiceRange)
            {
                var coords = new NetCoordinates(PlayerCoords.NetEntity, PlayerCoords.X + offset, PlayerCoords.Y);
                var uid = SEntMan.SpawnAtPosition(null, SEntMan.GetCoordinates(coords));
                SEntMan.EnsureComponent<ActiveListenerComponent>(uid).Range = range;
                SEntMan.EnsureComponent<TestListenerComponent>(uid);
                return uid;
            }

            var near = Microphone(SharedChatSystem.WhisperClearRange);
            var far = Microphone(SharedChatSystem.WhisperClearRange + 0.25f);
            var outside = Microphone(SharedChatSystem.WhisperMuffledRange);
            var shortRange = Microphone(1.5f, 1);
            var system = Server.System<ListeningSystem>();
            system.PingListeners(SPlayer, "Код двери.", "~~~ ~~~~~.", "Reptilian");

            var clear = GetEvents<ListenEvent>(near).Single();
            var muffled = GetEvents<ListenEvent>(far).Single();
            Assert.That(clear.Message, Is.EqualTo("Код двери."));
            Assert.That(muffled.Message, Is.EqualTo("~~~ ~~~~~."));
            Assert.That(clear.Language, Is.EqualTo("Reptilian"));
            Assert.That(muffled.Language, Is.EqualTo("Reptilian"));
            AssertEvent<ListenEvent>(outside, 0);
            AssertEvent<ListenEvent>(shortRange, 0);

            system.PingListeners(SPlayer, "Громкая речь.", null);
            Assert.That(GetEvents<ListenEvent>(outside).Single().Message, Is.EqualTo("Громкая речь."));
        });
    }
}
