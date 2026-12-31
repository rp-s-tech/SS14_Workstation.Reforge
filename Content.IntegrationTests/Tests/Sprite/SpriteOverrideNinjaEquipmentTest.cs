#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Shared.Clothing;
using Content.Shared.Inventory;
using Content.Shared.Toggleable;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class SpriteOverrideNinjaEquipmentTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task NinjaIndicators()
    {
        await Client.WaitAssertion(() =>
        {
            var wearer = CSpawn(null);
            CEntMan.AddComponent<InventoryComponent>(wearer);
            var appearance = Client.System<AppearanceSystem>();
            var gloves = CSpawn("ClothingHandsGlovesSpaceNinja");
            var shoes = CSpawn("ClothingShoesSpaceNinja");
            var suit = CSpawn("ClothingOuterSuitSpaceNinja");
            const string gloveMask = "green-equipped-HAND-unshaded";
            const string shoeMask = "equipped-FEET-unshaded";
            const string suitMask = "equipped-OUTERCLOTHING-unshaded";

            void Check(EntityUid uid, string slot, string state, string mask, bool active)
            {
                var rsi = CComp<SpriteComponent>(uid).BaseRSI!;
                var available = rsi.TryGetState(mask, out _);
                var visuals = new GetEquipmentVisualsEvent(wearer, slot);
                CEntMan.EventBus.RaiseLocalEvent(uid, visuals);
                Assert.That(visuals.Layers.Exists(l => l.Item2.State == state), Is.True, state);
                var layers = visuals.Layers.FindAll(l => l.Item2.State == mask);
                Assert.That(layers, Has.Count.EqualTo(available && active ? 1 : 0), mask);
                if (!available || !active)
                    return;

                var (key, layer) = layers[0];
                Assert.That(layer.Shader, Is.EqualTo("unshaded"));
                Assert.That(layer.RsiPath, Is.EqualTo(rsi.Path.ToString()));
                Assert.That(rsi[mask].Icons, Has.Length.EqualTo(4));
                Assert.That(visuals.Layers.FindAll(l => l.Item1 == key), Has.Count.EqualTo(1));

                // If a prototype already supplies the mask, the client must not add another one.
                var provided = new GetEquipmentVisualsEvent(wearer, slot);
                provided.Layers.Add(("prototype-mask", layer));
                CEntMan.EventBus.RaiseLocalEvent(uid, provided);
                Assert.That(provided.Layers.FindAll(l => l.Item2.State == mask), Has.Count.EqualTo(1));
            }

            foreach (var enabled in new[] { false, true, true, false })
            {
                appearance.SetData(gloves, ToggleableVisuals.Enabled, enabled);
                appearance.OnChangeData(gloves, CComp<SpriteComponent>(gloves));
                Check(gloves, "gloves", "equipped-HAND", gloveMask, enabled);
            }

            Check(shoes, "shoes", "equipped-FEET", shoeMask, true);
            Check(CSpawn("ClothingShoesBootsMag"), "shoes", "equipped-FEET", shoeMask, false);
            Check(suit, "outerClothing", "equipped-OUTERCLOTHING", suitMask, true);
            wearer = CSpawn("MobVox");
            Check(suit, "outerClothing", "equipped-OUTERCLOTHING-vox", suitMask, true);
            wearer = CSpawn("MobReptilian");
            Check(suit, "outerClothing", "equipped-OUTERCLOTHING-reptilian", suitMask, false);
        });
    }
}
