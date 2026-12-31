#nullable enable
using System.Linq;
using Content.Client.DamageState;
using Content.Client.Dragon;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Mobs;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class SpriteOverrideDragonTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task DragonEyesFollowDamageLayers()
    {
        await Client.WaitAssertion(() =>
        {
            var appearance = Client.System<AppearanceSystem>();
            var sprites = Client.System<SpriteSystem>();

            foreach (var prototype in new[] { "MobDragon", "MobDragonDungeon", "MobShark" })
            {
                var uid = CSpawn(prototype);
                var sprite = CComp<SpriteComponent>(uid);
                var rsi = sprite.BaseRSI!;
                var separateEyes = rsi.TryGetState("alive-eyes", out var eyeState);
                if (separateEyes)
                {
                    Assert.That(prototype, Is.Not.EqualTo("MobShark"));
                    Assert.That(eyeState!.Delays, Is.EqualTo(rsi["alive"].Delays));
                    Assert.That(eyeState.Icons.Length, Is.EqualTo(rsi["alive"].Icons.Length));
                    Assert.That(rsi["alive-unshaded"].Delays, Is.EqualTo(eyeState.Delays));
                }

                // The first appearance update can precede any replicated damage data.
                foreach (var state in new MobState?[] { null, MobState.Critical, MobState.Dead, MobState.Alive })
                {
                    if (prototype == "MobShark" && state == MobState.Critical)
                        continue;

                    if (state is { } damageState)
                        appearance.SetData(uid, MobStateVisuals.State, damageState);
                    appearance.OnChangeData(uid, sprite);
                    Assert.That(sprites.TryGetLayer(uid, DamageStateVisualLayers.BaseUnshaded, out var accent, false), Is.True);
                    Assert.That(accent!.ShaderPrototype?.Id, Is.EqualTo(separateEyes ? null : "unshaded"), prototype);
                    Assert.That(sprites.TryGetLayer(uid, DragonSpriteOverrideSystem.EyeLayer, out var eyes, false),
                        Is.EqualTo(separateEyes), prototype);
                    if (!separateEyes)
                        continue;

                    Assert.That(sprite.AllLayers.Count(layer => layer.RsiState == "alive-eyes"), Is.EqualTo(1));
                    var alive = state is null or MobState.Alive;
                    Assert.That(eyes!.Visible, Is.EqualTo(alive));
                    Assert.That(eyes.ShaderPrototype?.Id, Is.EqualTo("unshaded"));
                    if (!alive)
                        continue;

                    sprites.LayerSetAnimationTime(uid, DamageStateVisualLayers.Base, 0.41f);
                    appearance.OnChangeData(uid, sprite);
                    Assert.That(sprites.TryGetLayer(uid, DamageStateVisualLayers.Base, out var body, false), Is.True);
                    Assert.That(eyes.AnimationFrame, Is.EqualTo(body!.AnimationFrame));
                }
            }
        });
    }
}
