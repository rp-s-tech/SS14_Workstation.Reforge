#nullable enable
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Charges.Systems;
using Content.Shared.Toggleable;
using Content.Shared.Weapons.Melee.EnergySword;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Interaction;

public sealed class ToySwordPaintTest : InteractionTest
{
    [SidedDependency(Side.Server)] private SharedChargesSystem _charges = default!;
    [SidedDependency(Side.Server)] private SharedAppearanceSystem _appearance = default!;
    [SidedDependency(Side.Server)] private EnergySwordSystem _swords = default!;
    [SidedDependency(Side.Client)] private SharedAppearanceSystem _clientAppearance = default!;

    [Test]
    public async Task RecolorToyBlade()
    {
        var sword = await SpawnTarget("ToySword");
        var crayon = ToServer(await PlaceInHands("CrayonRed"));
        var before = _charges.GetCurrentCharges(crayon);
        Assert.That(_appearance.TryGetData<Color>(ToServer(sword), ToggleableVisuals.Color, out var initial));

        await Interact(awaitDoAfters: false);
        await CancelDoAfters();
        Assert.That(_charges.GetCurrentCharges(crayon), Is.EqualTo(before));
        Assert.That(_appearance.TryGetData<Color>(ToServer(sword), ToggleableVisuals.Color, out var unchanged));
        Assert.That(unchanged, Is.EqualTo(initial));

        await Interact();
        Assert.That(_charges.GetCurrentCharges(crayon), Is.EqualTo(before - 1));
        Assert.That(_appearance.TryGetData<Color>(ToServer(sword), ToggleableVisuals.Color, out var red));
        Assert.That(red, Is.EqualTo(Color.Red));

        await PlaceInHands("CrayonBlack");
        await Interact();
        await RunTicks(5);
        Assert.That(Target, Is.EqualTo(sword));
        Assert.That(_clientAppearance.TryGetData<Color>(ToClient(sword), ToggleableVisuals.Color, out var black));
        Assert.That(black, Is.EqualTo(Color.Black));
    }

    [Test]
    public async Task RealSwordCannotBePainted()
    {
        var sword = ToServer(await SpawnTarget("EnergySword"));
        Assert.That(_swords.CanPaintToy(sword), Is.False);
    }
}
