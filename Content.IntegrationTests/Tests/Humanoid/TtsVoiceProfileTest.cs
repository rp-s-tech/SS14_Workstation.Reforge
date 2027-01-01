#nullable enable
using System.Linq;
using System.Text.Json;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Humanoid;
using Content.Shared.Preferences;
using Content.Shared.Workstation.Tts;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Humanoid;

[TestOf(typeof(HumanoidCharacterProfile))]
public sealed class TtsVoiceProfileTest : GameTest
{
    [SidedDependency(Side.Server)] private HumanoidProfileSystem _profiles = default!;
    private static readonly EntProtoId Human = "MobHuman";

    [Test]
    public async Task VoiceSurvivesCopyAndResetsOnReapply()
    {
        await Server.WaitAssertion(() =>
        {
            var id = SProtoMan.EnumeratePrototypes<TtsVoicePrototype>().First().ID;
            var original = HumanoidCharacterProfile.DefaultWithSpecies();
            var profile = original.WithTtsVoiceId(id);
            var copy = new HumanoidCharacterProfile(profile);

            Assert.That(original.TtsVoiceId, Is.Null);
            Assert.That(profile.WithTtsVoiceId(null), Is.Not.EqualTo(profile));
            Assert.That(copy, Is.EqualTo(profile));
            Assert.That(copy.GetHashCode(), Is.EqualTo(profile.GetHashCode()));
            Assert.That(copy.WithAge(50).TtsVoiceId, Is.EqualTo(id));

            var body = SSpawn(Human);
            _profiles.ApplyProfileTo(body, copy);
            Assert.That(SComp<TtsVoiceComponent>(body).VoiceId, Is.EqualTo(id));
            Assert.That(SComp<HumanoidProfileComponent>(body).Voice, Is.EqualTo(original.Voice));

            _profiles.ApplyProfileTo(body, original);
            Assert.That(SComp<TtsVoiceComponent>(body).VoiceId, Is.Null);
        });
    }

    [Test]
    public async Task LegacyProfileKeepsDistinctHairAndFacialHair()
    {
        await Server.WaitAssertion(() =>
        {
            using var markings = JsonDocument.Parse("[]");
            var old = new Profile
            {
                CharacterName = "John Doe",
                Species = "Human",
                Sex = "Male",
                Gender = "Male",
                EyeColor = "#000000",
                SkinColor = "#FFFFFF",
                Markings = markings,
                HairName = "HumanHairAfro",
                HairColor = "#445566",
                FacialHairName = "HumanFacialHairAbe",
                FacialHairColor = "#112233",
            };
            var prefs = (ServerPreferencesManager)Server.ResolveDependency<IServerPreferencesManager>();
            var profile = prefs.ConvertProfiles(old);
            var head = profile.Appearance.Markings["Head"];
            var hair = head[HumanoidVisualLayers.Hair].Single();
            var beard = head[HumanoidVisualLayers.FacialHair].Single();
            Assert.That(hair.MarkingId.Id, Is.EqualTo(old.HairName));
            Assert.That(hair.MarkingColors.Single(), Is.EqualTo(Color.FromHex(old.HairColor)));
            Assert.That(beard.MarkingId.Id, Is.EqualTo(old.FacialHairName));
            Assert.That(beard.MarkingColors.Single(), Is.EqualTo(Color.FromHex(old.FacialHairColor)));
        });
    }

    [Test]
    public async Task LegacyVoiceAndInvalidSelection()
    {
        await Server.WaitAssertion(() =>
        {
            var id = SProtoMan.EnumeratePrototypes<TtsVoicePrototype>()
                .First(p => !SProtoMan.HasIndex<EmoteSoundsPrototype>(p.ID)).ID;
            var legacy = HumanoidCharacterProfile.DefaultWithSpecies().WithVoice(id);
            var migrated = legacy.Validated(ServerSession!, Server.InstanceDependencyCollection);

            Assert.That(migrated.TtsVoiceId, Is.EqualTo(id));
            Assert.That(SProtoMan.HasIndex(migrated.Voice), Is.True);

            var invalid = migrated.WithTtsVoiceId("missing-voice-for-profile-test");
            invalid.EnsureValid(ServerSession!, Server.InstanceDependencyCollection);
            Assert.That(invalid.TtsVoiceId, Is.Null);
            Assert.That(invalid.Voice, Is.EqualTo(migrated.Voice));
        });
    }
}
