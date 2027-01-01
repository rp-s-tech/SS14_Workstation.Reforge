using System.Linq;
using Content.IntegrationTests.Tests.Interaction;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class HandcraftTest : InteractionTest
{
    [TestCase("BeerBox", "BeerBoxEmpty")]
    [TestCase("ChaplainCross", "ChaplainCross")]
    public async Task CraftWoodenItem(string recipe, string item)
    {
        await PlaceInHands("MaterialWoodPlank", 5);
        await CraftItem(recipe);
        await FindEntity(item);
        await FindEntity("MaterialWoodPlank", shouldSucceed: false);
    }

    [Test]
    public async Task CrateNeedsFivePlanks()
    {
        await PlaceInHands("MaterialWoodPlank", 4);
        await CraftItem("BeerBox", shouldSucceed: false);
        await FindEntity("BeerBoxEmpty", shouldSucceed: false);
    }

    [Test]
    public async Task CancelCrateReturnsPlanks()
    {
        await SpawnEntity(("MaterialWoodPlank", 5), SEntMan.GetCoordinates(TargetCoords));
        await RunTicks(5);
        await Server.WaitPost(() => { _ = SConstruction.TryStartItemConstruction("BeerBox", SEntMan.GetEntity(Player)); });
        await RunTicks(1);
        Assert.That(ActiveDoAfters.Count(), Is.EqualTo(1));
        await CancelDoAfters();
        await FindEntity("BeerBoxEmpty", shouldSucceed: false);
        await AssertEntityLookup(("MaterialWoodPlank", 5));
    }
}
