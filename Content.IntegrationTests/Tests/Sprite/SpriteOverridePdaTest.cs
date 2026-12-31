#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Shared.Light;
using Content.Shared.PDA;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;
using static Content.Client.PDA.PdaVisualizerSystem;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class SpriteOverridePdaTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task CardAndLightFollowTheCase()
    {
        await Client.WaitAssertion(() =>
        {
            var appearance = Client.System<AppearanceSystem>();
            var sprites = Client.System<SpriteSystem>();
            var captain = CSpawn("CaptainPDA");
            var rsi = CComp<SpriteComponent>(captain).BaseRSI!;
            var alternate = rsi.TryGetState("ws-id_overlay", out _);
            Assert.That(rsi.TryGetState("ws-light_overlay", out _), Is.EqualTo(alternate));
            var prefix = alternate ? "ws-" : "";

            void Check(EntityUid uid, string body, string layout, string suffix = "")
            {
                var sprite = CComp<SpriteComponent>(uid);
                appearance.SetData(uid, PdaVisuals.PdaType, body);
                foreach (var (card, light) in new[] { (false, false), (true, false), (true, true), (false, true) })
                {
                    appearance.SetData(uid, PdaVisuals.IdCardInserted, card);
                    appearance.SetData(uid, UnpoweredFlashlightVisuals.LightOn, light);
                    appearance.OnChangeData(uid, sprite);
                    Layer(PdaVisualLayers.Base, body, true);
                    Layer(PdaVisualLayers.IdLight, layout + "id_overlay" + suffix, card);
                    Layer(PdaVisualLayers.Flashlight, layout + "light_overlay" + suffix, light);
                }

                void Layer(PdaVisualLayers key, string expected, bool visible)
                {
                    Assert.That(sprites.LayerMapTryGet((uid, sprite), key, out var index, false), Is.True, body);
                    Assert.That(sprites.LayerGetRsiState((uid, sprite), index).Name, Is.EqualTo(expected), body);
                    Assert.That(sprites.TryGetLayer((uid, sprite), index, out var layer, false), Is.True, body);
                    Assert.That(layer!.Visible, Is.EqualTo(visible), expected);
                }
            }

            Check(captain, "pda-captain", prefix);
            Check(captain, "pda-tramdriver", "");
            Check(captain, "pda", prefix);
            Check(CSpawn("NinjaPDA"), "pda-ninja", prefix);
            Check(CSpawn("TramDriverPDA"), "pda-tramdriver", "");
            Check(CSpawn("LibrarianPDA"), "pda-library", "", "_wide");
            Check(CSpawn("WizardPDA"), "pda-wizard", "", "_wide");
        });
    }
}
