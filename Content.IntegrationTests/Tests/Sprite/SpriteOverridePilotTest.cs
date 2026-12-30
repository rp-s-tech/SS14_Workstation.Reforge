#nullable enable
using System.IO;
using System.Security.Cryptography;
using Content.Client.Tools;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Clothing;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Inventory;
using Content.Shared.Tools.Components;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class SpriteOverridePilotTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task PilotVisuals()
    {
        await Client.WaitAssertion(() =>
        {
            var cache = Client.ResolveDependency<IResourceCache>();
            var sprites = Client.System<SpriteSystem>();
            var wearer = CSpawn(null);
            CEntMan.AddComponent<InventoryComponent>(wearer);

            EntityUid Check(string prototype, string path, string checksum, params string[] changedStates)
            {
                var uid = CSpawn(prototype);
                var sprite = CEntMan.GetComponent<SpriteComponent>(uid);
                var root = $"/Textures/{path}.rsi";
                var rsi = cache.GetResource<RSIResource>(root, useFallback: false).RSI;
                Assert.That(sprite.BaseRSI, Is.SameAs(rsi), prototype);
                Assert.That(sprite.Icon, Is.Not.Null, prototype);
                foreach (var state in changedStates)
                    Assert.That(rsi.TryGetState(state, out _), Is.True, $"{prototype} {state}");

                foreach (var location in new[] { HandLocation.Left, HandLocation.Right })
                {
                    var hand = new GetInhandVisualsEvent(wearer, location);
                    CEntMan.EventBus.RaiseLocalEvent(uid, hand);
                    var expected = location == HandLocation.Left ? "inhand-left" : "inhand-right";
                    Assert.That(hand.Layers.Exists(layer => layer.Item2.State == expected && layer.Item2.RsiPath == root),
                        Is.True, $"{prototype} {expected}");
                    Assert.That(rsi[expected].Icons, Has.Length.EqualTo(4), $"{prototype} {expected}");
                }

                // A plain upstream checkout has the same state names. In the staged run verify the
                // actual PNGs mounted in the client's VFS, concatenated in the listed order.
                if (Environment.GetEnvironmentVariable("SS14_SPRITE_PILOT") == "1")
                {
                    using var data = new MemoryStream();
                    foreach (var state in changedStates)
                    {
                        using var stream = cache.ContentFileRead($"{root}/{state}.png");
                        stream.CopyTo(data);
                    }

                    Assert.That(Convert.ToHexStringLower(SHA256.HashData(data.ToArray())), Is.EqualTo(checksum), root);
                }

                return uid;
            }

            void CheckCap(string color, string checksum)
            {
                var cap = Check($"ClothingHeadHatSurgcap{color}", $"Clothing/Head/Hats/surgcap_{color.ToLowerInvariant()}",
                    checksum, "equipped-HELMET", "icon");
                var equipped = new GetEquipmentVisualsEvent(wearer, "head");
                CEntMan.EventBus.RaiseLocalEvent(cap, equipped);
                var rsi = CEntMan.GetComponent<SpriteComponent>(cap).BaseRSI!;
                Assert.That(equipped.Layers.Exists(layer => layer.Item2.State == "equipped-HELMET"
                    && layer.Item2.RsiPath == rsi.Path.ToString()), Is.True, color);
                Assert.That(rsi["equipped-HELMET"].Icons, Has.Length.EqualTo(4), color);
                Assert.That(rsi["equipped-HELMET-vox"].Icons, Has.Length.EqualTo(4), color);
            }

            CheckCap("Blue", "6ae1632f6328f3efbcc6e3e6a3ccdfad096dd664e4eda8ef571c893d98f807a5");
            CheckCap("Green", "ae4832b1531c9268667937ad2555468ffd0fd978ff2305944fb6fef8c1a124d6");
            CheckCap("Purple", "6e7c049b1caa39feb8002bd640cb66027b7514b8d2190a5e60c87195a774bdf0");
            Check("Screwdriver", "Objects/Tools/screwdriver",
                "9856ac1653e78c5fd799f11a287db0ee8869c5804167f644270587f699675afe",
                "screwdriver-map", "screwdriver-screwybits", "screwdriver");
            Check("Wirecutter", "Objects/Tools/wirecutters",
                "b5e6c3c0583be53e1fc6f50d6e5e2112fc7a26fc9f5c57e86d5553b188eb8a20",
                "cutters-cutty-thingy", "cutters-map", "cutters");
            var drill = Check("PowerDrill", "Objects/Tools/drill",
                "e050bd2df112679b4b103e614995fadf895f17db8637915f75396a11200ab9e6",
                "drill_bolt", "drill_screw", "inhand-left", "inhand-right");
            var tools = Client.System<ToolSystem>();
            var modes = CEntMan.GetComponent<MultipleToolComponent>(drill);
            Assert.That(modes.Entries, Has.Length.EqualTo(2));
            for (var i = 0; i < 3; i++)
            {
                modes.CurrentEntry = (uint) (i % 2);
                tools.SetMultipleTool(drill, modes);
                Assert.That(sprites.LayerGetRsiState(drill, 0).Name, Is.EqualTo(i == 1 ? "drill_bolt" : "drill_screw"));
            }
        });
    }
}
