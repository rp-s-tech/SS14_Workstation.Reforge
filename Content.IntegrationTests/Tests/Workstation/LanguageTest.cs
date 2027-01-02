#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Mind;
using Content.Server.Workstation.Languages;
using Content.Shared.Humanoid;
using Content.Shared.Preferences;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class LanguageTest : GameTest
{
    private WorkstationLanguageSystem EnableLanguages()
    {
        Server.CfgMan.SetCVar(WorkstationLanguageCVars.Enabled, true);
        return Server.System<WorkstationLanguageSystem>();
    }

    [TestCase("Reptilian")]
    [TestCase("Moth")]
    [TestCase("Diona")]
    [TestCase("Arachnid")]
    [TestCase("SlimePerson")]
    [TestCase("Dwarf")]
    [TestCase("Vox")]
    [TestCase("Vulpkanin")]
    [RunOnSide(Side.Server)]
    public void SpeakerCanSelectOnlyOwnLanguageAndReturnToCommon(string species)
    {
        var languages = EnableLanguages();
        var speaker = SSpawn("MobHuman");
        Server.System<HumanoidProfileSystem>().ApplyProfileTo(speaker, new HumanoidCharacterProfile().WithSpecies(species));
        var foreign = species == "Reptilian" ? "Moth" : "Reptilian";

        Assert.That(languages.GetLanguage(speaker), Is.Null);
        Assert.That(languages.TrySetLanguage(speaker, species), Is.True);
        Assert.That(languages.TrySetLanguage(speaker, foreign), Is.False);
        Assert.That(languages.TrySetLanguage(speaker, "UnknownLanguage"), Is.False);
        Assert.That(languages.GetLanguage(speaker), Is.EqualTo(species));
        Assert.That(languages.TrySetLanguage(speaker, null), Is.True);
        Assert.That(languages.GetLanguage(speaker), Is.Null);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void ProfileChangeInvalidatesPreviousLanguage()
    {
        var languages = EnableLanguages();
        var speaker = SSpawn("MobReptilian");
        Assert.That(languages.TrySetLanguage(speaker, "Reptilian"), Is.True);
        Server.System<HumanoidProfileSystem>().ApplyProfileTo(speaker, new HumanoidCharacterProfile().WithSpecies("Moth"));
        Assert.That(languages.GetLanguage(speaker), Is.Null);
        Assert.That(languages.Understands(speaker, "Reptilian"), Is.False);
        Assert.That(languages.TrySetLanguage(speaker, "Moth"), Is.True);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void UnderstandingIsIndependentOfSelectedLanguage()
    {
        var languages = EnableLanguages();
        var listener = SSpawn("MobReptilian");
        var human = SSpawn("MobHuman");
        var ghost = SSpawn("MobObserver");

        Assert.That(languages.GetLanguage(listener), Is.Null);
        Assert.That(languages.Understands(listener, "Reptilian"), Is.True);
        Assert.That(languages.Understands(listener, "Moth"), Is.False);
        Assert.That(languages.Understands(human, "Reptilian"), Is.False);
        Assert.That(languages.TrySetLanguage(human, "Reptilian"), Is.False);
        Assert.That(languages.Understands(ghost, "Reptilian"), Is.True);
        Assert.That(languages.Understands(ghost, "Moth"), Is.True);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void MindTransferClearsSelectionOnOldBody()
    {
        var languages = EnableLanguages();
        var minds = Server.System<MindSystem>();
        var original = SSpawn("MobReptilian");
        var next = SSpawn("MobReptilian");
        var mind = minds.CreateMind(null).Owner;
        try
        {
            minds.TransferTo(mind, original);
            Assert.That(languages.TrySetLanguage(original, "Reptilian"), Is.True);
            Assert.That(languages.GetLanguage(original), Is.EqualTo("Reptilian"));
            minds.TransferTo(mind, next);
            Assert.That(languages.GetLanguage(original), Is.Null);
            Assert.That(languages.GetLanguage(next), Is.Null);
        }
        finally
        {
            minds.WipeMind(mind);
            // Both containers retain the last mind for network state until the bodies are removed.
            SEntMan.DeleteEntity(original);
            SEntMan.DeleteEntity(next);
            SEntMan.DeleteEntity(mind);
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void DisablingLanguagesClearsSelectionEvenAfterReenable()
    {
        var languages = EnableLanguages();
        var speaker = SSpawn("MobReptilian");
        Assert.That(languages.TrySetLanguage(speaker, "Reptilian"), Is.True);
        Server.CfgMan.SetCVar(WorkstationLanguageCVars.Enabled, false);
        Assert.That(languages.GetLanguage(speaker), Is.Null);
        Assert.That(languages.TrySetLanguage(speaker, "Reptilian"), Is.False);
        Server.CfgMan.SetCVar(WorkstationLanguageCVars.Enabled, true);
        Assert.That(languages.GetLanguage(speaker), Is.Null);
        Assert.That(languages.TrySetLanguage(speaker, "Reptilian"), Is.True);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void RenderingMasksWordsAndNumbersButKeepsPunctuation()
    {
        var languages = EnableLanguages();
        const string text = "Шлюз,  PIN 1234! ~~~ ~в~~~.";
        var rendered = languages.Render(text, "Reptilian");
        Assert.That(rendered, Is.EqualTo(languages.Render(text, "Reptilian")));
        Assert.That(rendered, Is.Not.EqualTo(languages.Render(text, "Moth")));
        Assert.That(rendered, Has.Length.EqualTo(text.Length));
        Assert.That(rendered, Does.Not.Contain("Шлюз"));
        Assert.That(rendered, Does.Not.Contain("PIN"));
        Assert.That(rendered, Does.Not.Match(@"\d"));
        for (var i = 0; i < text.Length; i++)
        {
            if (!char.IsLetterOrDigit(text[i]))
                Assert.That(rendered[i], Is.EqualTo(text[i]));
        }
    }
}
