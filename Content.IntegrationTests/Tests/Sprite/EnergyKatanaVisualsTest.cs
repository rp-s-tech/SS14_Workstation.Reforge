#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Inventory;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class EnergyKatanaVisualsTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task GlowFollowsBaseLayer()
    {
        await Client.WaitAssertion(() =>
        {
            CheckKatana("EnergyKatana", true);
            CheckKatana("Katana", false);
        });
    }

    private void CheckKatana(string prototype, bool energy)
    {
        var uid = CSpawn(prototype);
        var sprite = CComp<SpriteComponent>(uid);
        var sprites = Client.System<SpriteSystem>();
        var rsi = sprite.BaseRSI!;
        var glow = energy && rsi.TryGetState("icon-unshaded", out _);
        if (Environment.GetEnvironmentVariable("SS14_SPRITE_PILOT") == "1")
            Assert.That(glow, Is.EqualTo(energy), prototype);

        void CheckLayers(SpriteComponent target, string state, int directions)
        {
            Assert.That(target.LayerData.Count, Is.EqualTo(glow ? 2 : 1), prototype);
            var body = target.LayerData[0];
            Assert.That(body.Visible, Is.True);
            Assert.That(body.State.Name, Is.EqualTo(state));
            Assert.That(body.ActualRsi, Is.SameAs(rsi));
            if (!glow)
                return;

            var light = target.LayerData[1];
            var name = state + "-unshaded";
            Assert.That(light.State.Name, Is.EqualTo(name));
            Assert.That(light.ActualRsi, Is.SameAs(rsi));
            Assert.That(light.Visible, Is.True);
            Assert.That(light.ShaderPrototype?.Id, Is.EqualTo("unshaded"));
            Assert.That(rsi[name].Icons, Has.Length.EqualTo(directions));
            Assert.That(rsi[name].Delays, Has.Length.EqualTo(5));
            Assert.That(rsi[name].Delays, Has.All.EqualTo(0.2f).Within(0.001f));
        }

        CheckLayers(sprite, "icon", 1);
        foreach (var hand in new[] { HandLocation.Left, HandLocation.Right })
        {
            var wearer = CSpawn(null);
            CEntMan.AddComponent<InventoryComponent>(wearer);
            var target = CEntMan.AddComponent<SpriteComponent>(wearer);
            var ev = new GetInhandVisualsEvent(wearer, hand);
            CEntMan.EventBus.RaiseLocalEvent(uid, ev);
            var keys = new HashSet<string>();
            foreach (var (key, layer) in ev.Layers)
            {
                Assert.That(keys.Add(key), Is.True, key);
                sprites.AddLayer((wearer, target), layer, null);
            }
            CheckLayers(target, hand == HandLocation.Left ? "inhand-left" : "inhand-right", 4);
        }
    }
}
