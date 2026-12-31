#nullable enable
using Content.Client.Inventory;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Inventory.Events;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class PetClothingVisualsTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task PetLayers()
    {
        await Client.WaitAssertion(() =>
        {
            var hamster = CSpawn("MobHamster");
            var hamlet = CSpawn("MobHamsterHamlet");
            var mothroach = CSpawn("MobMothroach");
            var sprites = Client.System<SpriteSystem>();
            var inventory = Client.System<ClientInventorySystem>();

            void Check(EntityUid wearer, string prototype, string slot, string state)
            {
                var item = CSpawn(prototype);
                Assert.That(inventory.TryGetSlot(wearer, slot, out var definition), Is.True, prototype);
                CEntMan.EventBus.RaiseLocalEvent(item, new GotEquippedEvent(wearer, item, definition!));
                var layers = CComp<InventorySlotsComponent>(wearer).VisualLayerKeys[slot];
                Assert.That(layers, Has.Count.EqualTo(1), $"{prototype} must not be displaced twice");
                var key = $"{slot}-0";
                Assert.That(sprites.LayerMapTryGet(wearer, key, out var index, false), Is.True, prototype);
                Assert.That(sprites.LayerGetRsiState(wearer, index).Name, Is.EqualTo(state), prototype);
                CEntMan.EventBus.RaiseLocalEvent(item, new GotUnequippedEvent(wearer, item, definition!));
                CEntMan.EventBus.RaiseLocalEvent(wearer, new DidUnequipEvent(wearer, item, definition!));
                Assert.That(sprites.LayerMapTryGet(wearer, key, out _, false), Is.False, prototype);
            }

            foreach (var tie in new[] { "ClothingNeckTieRed", "ClothingNeckTieSci" })
            {
                Check(mothroach, tie, "neck", "equipped-NECK-mothroach");
                Check(hamster, tie, "neck", "equipped-NECK-hamster");
                Check(hamlet, tie, "neck", "equipped-NECK-hamster");
            }

            foreach (var mask in new[] { "ClothingMaskGasCaptain", "ClothingMaskGasSecurity", "ClothingMaskBreathMedicalSecurity" })
                Check(hamlet, mask, "mask", "equipped-MASK-hamlet");

            Check(hamster, "ClothingMaskGasCaptain", "mask", "equipped-MASK-hamster");
            Check(hamlet, "ClothingMaskClown", "mask", "equipped-MASK-hamster");
        });
    }
}
