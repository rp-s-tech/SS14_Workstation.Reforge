#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.Charges.Systems;
using Content.Shared.Crayon;
using Content.Shared.Toggleable;
using Content.Shared.Weapons.Melee.EnergySword;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class ToySwordPaletteTest : InteractionTest
{
    [SidedDependency(Side.Server)] private SharedChargesSystem _charges = default!;
    [SidedDependency(Side.Server)] private SharedAppearanceSystem _appearance = default!;
    [SidedDependency(Side.Client)] private SharedAppearanceSystem _clientAppearance = default!;
    [SidedDependency(Side.Server)] private EnergySwordSystem _swords = default!;

    [Test]
    public async Task RepaintSameToyWithEveryBoxColor()
    {
        var sword = await SpawnTarget("ToySword");
        var serverSword = ToServer(sword);
        var clientSword = ToClient(sword);
        string[] palette =
        [
            "CrayonBlack", "CrayonWhite", "CrayonRed", "CrayonOrange",
            "CrayonYellow", "CrayonGreen", "CrayonBlue", "CrayonPurple",
        ];

        foreach (var id in palette)
        {
            var crayon = ToServer(await PlaceInHands(id));
            var pigment = SComp<CrayonComponent>(crayon).Color;
            var expected = pigment.WithAlpha(1f);
            var before = _charges.GetCurrentCharges(crayon);

            await Interact();
            await RunTicks(5);

            Assert.That(Target, Is.EqualTo(sword), id);
            Assert.That(_charges.GetCurrentCharges(crayon), Is.EqualTo(before - 1), id);
            Assert.That(SComp<EnergySwordComponent>(serverSword).ActivatedColor, Is.EqualTo(expected), id);
            Assert.That(CComp<EnergySwordComponent>(clientSword).ActivatedColor, Is.EqualTo(expected), id);
            Assert.That(_appearance.TryGetData<Color>(serverSword, ToggleableVisuals.Color, out var serverColor), id);
            Assert.That(_clientAppearance.TryGetData<Color>(clientSword, ToggleableVisuals.Color, out var clientColor), id);
            Assert.That(serverColor, Is.EqualTo(expected), id);
            Assert.That(clientColor, Is.EqualTo(expected), id);
        }
    }

    [Test]
    public async Task LastChargeIsUsedOnlyOnCompletion()
    {
        var sword = ToServer(await SpawnTarget("ToySword"));
        var crayon = ToServer(await PlaceInHands("CrayonWhite"));
        await Server.WaitPost(() => _charges.SetCharges(crayon, 1));
        var original = SComp<EnergySwordComponent>(sword).ActivatedColor;
        await Interact(awaitDoAfters: false);
        await CancelDoAfters();
        Assert.That(_charges.GetCurrentCharges(crayon), Is.EqualTo(1));
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(original));

        await Interact();
        await RunTicks(5);
        Assert.That(SEntMan.Deleted(crayon), Is.True);
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(Color.White));
    }

    [Test]
    public async Task ReplacingCrayonCancelsWithoutChargingEitherItem()
    {
        var sword = ToServer(await SpawnTarget("ToySword"));
        var original = SComp<EnergySwordComponent>(sword).ActivatedColor;
        var first = ToServer(await PlaceInHands("CrayonBlack"));
        var before = _charges.GetCurrentCharges(first);
        await Interact(awaitDoAfters: false);
        var action = ActiveDoAfters.Single();

        await Drop();
        var second = ToServer(await PlaceInHands("CrayonWhite"));
        var secondBefore = _charges.GetCurrentCharges(second);
        await RunTicks(5);

        Assert.That(action.Cancelled);
        Assert.That(_charges.GetCurrentCharges(first), Is.EqualTo(before));
        Assert.That(_charges.GetCurrentCharges(second), Is.EqualTo(secondBefore));
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(original));
    }

    [Test]
    public async Task ReplacingTargetAtSamePositionCancelsPainting()
    {
        var original = ToServer(await SpawnTarget("ToySword"));
        var crayon = ToServer(await PlaceInHands("CrayonBlack"));
        var before = _charges.GetCurrentCharges(crayon);
        await Interact(awaitDoAfters: false);
        var action = ActiveDoAfters.Single();

        await Server.WaitPost(() => SEntMan.DeleteEntity(original));
        var replacement = ToServer(await SpawnTarget("ToySword"));
        Assert.That(action.Cancelled);
        Assert.That(_charges.GetCurrentCharges(crayon), Is.EqualTo(before));
        Assert.That(SComp<EnergySwordComponent>(replacement).ActivatedColor, Is.Not.EqualTo(Color.Black));
    }

    [Test]
    public async Task RainbowSelectionDuringPaintingAppliesToNextCoat()
    {
        var sword = ToServer(await SpawnTarget("ToySword"));
        var crayon = await PlaceInHands("CrayonRainbow");
        var serverCrayon = ToServer(crayon);
        var before = _charges.GetCurrentCharges(serverCrayon);
        await UseInHand();
        await RunTicks(5);
        await SendBui(CrayonUiKey.Key, new CrayonColorMessage(Color.Black), crayon);
        Assert.That(SComp<CrayonComponent>(serverCrayon).Color, Is.EqualTo(Color.Black));

        await Interact(awaitDoAfters: false);
        Assert.That(ActiveDoAfters.Count(), Is.EqualTo(1));
        await SendBui(CrayonUiKey.Key, new CrayonColorMessage(Color.White), crayon);
        Assert.That(SComp<CrayonComponent>(serverCrayon).Color, Is.EqualTo(Color.White));
        await AwaitDoAfters();
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(Color.Black));
        Assert.That(_charges.GetCurrentCharges(serverCrayon), Is.EqualTo(before - 1));

        await Interact();
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(Color.White));
        Assert.That(_charges.GetCurrentCharges(serverCrayon), Is.EqualTo(before - 2));
    }

    [Test]
    public async Task PaintCannotChangeRealBlade()
    {
        var sword = ToServer(await SpawnTarget("EnergySword"));
        var original = SComp<EnergySwordComponent>(sword).ActivatedColor;
        var other = original == Color.Black ? Color.White : Color.Black;
        await Server.WaitPost(() => _swords.PaintToy(sword, other));
        Assert.That(SComp<EnergySwordComponent>(sword).ActivatedColor, Is.EqualTo(original));
        Assert.That(_appearance.TryGetData<Color>(sword, ToggleableVisuals.Color, out var color));
        Assert.That(color, Is.EqualTo(original));
    }
}
