#nullable enable
using Content.Server.Workstation.StationGoals;
using NUnit.Framework;

namespace Content.Tests.Server.Workstation;

[TestFixture]
public sealed class StationGoalModePolicyTest
{
    [TestCase(null, "Extended", false)]
    [TestCase("", ",Extended,", false)]
    [TestCase(" ", " , ", false)]
    [TestCase("Extended", "", false)]
    [TestCase("Extended", " , , ", false)]
    [TestCase("Extended", "ExtendedPlus", false)]
    [TestCase("ExtendedPlus", "Extended", false)]
    [TestCase("Extended", "extended", false)]
    [TestCase("CustomMode", "Extended, , CustomMode ,Traitor", true)]
    [TestCase("Deathmatch", "Deathmatch", true)]
    public void MatchesWholePresetIds(string? preset, string allowed, bool expected)
    {
        Assert.That(StationGoalModePolicy.Allows(preset, 1, allowed, 1, 0), Is.EqualTo(expected));
    }

    [TestCase(0, 0, 0, false)]
    [TestCase(1, 0, 0, true)]
    [TestCase(1000, 1, 0, true)]
    [TestCase(4, 5, 10, false)]
    [TestCase(5, 5, 10, true)]
    [TestCase(10, 5, 10, true)]
    [TestCase(11, 5, 10, false)]
    [TestCase(5, 5, 5, true)]
    [TestCase(5, 6, 4, false)]
    [TestCase(1, -1, 0, false)]
    [TestCase(1, 1, -1, false)]
    public void RequiresCrewWithinInclusiveLimits(int crew, int min, int max, bool expected)
    {
        Assert.That(StationGoalModePolicy.Allows("Extended", crew, "Extended", min, max), Is.EqualTo(expected));
    }
}
