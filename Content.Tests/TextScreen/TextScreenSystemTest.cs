using Content.Client.TextScreen;
using NUnit.Framework;

namespace Content.Tests.TextScreen;

[TestFixture]
public sealed class TextScreenSystemTest
{
    [Test]
    public void RussianAlphabetMapsToLowercaseStates()
    {
        const string alphabet = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
        foreach (var letter in alphabet)
        {
            var state = letter.ToString();
            Assert.That(TextScreenSystem.GetStateFromChar(letter), Is.EqualTo(state));
            Assert.That(TextScreenSystem.GetStateFromChar(char.ToUpperInvariant(letter)), Is.EqualTo(state));
        }
    }

    [Test]
    [SetCulture("tr-TR")]
    public void LatinLettersAndTimerStatesAreCultureIndependent()
    {
        Assert.That(TextScreenSystem.GetStateFromChar('I'), Is.EqualTo("i"));
        Assert.That(TextScreenSystem.GetStateFromChar('0'), Is.EqualTo("0"));
        Assert.That(TextScreenSystem.GetStateFromChar(':'), Is.EqualTo("colon"));
        Assert.That(TextScreenSystem.GetStateFromChar('-'), Is.EqualTo("dash"));
    }

    [Test]
    public void UnsupportedCharactersLeaveAnEmptyCell()
    {
        Assert.That(TextScreenSystem.GetStateFromChar(null), Is.Null);
        foreach (var character in " \nІЇҐΩé١")
            Assert.That(TextScreenSystem.GetStateFromChar(character), Is.Null);
    }
}
