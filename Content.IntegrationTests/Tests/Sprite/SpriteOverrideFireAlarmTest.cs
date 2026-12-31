#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Shared.AlertLevel;
using Content.Shared.Atmos.Monitor;
using Content.Shared.Power;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed class SpriteOverrideFireAlarmTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    [Test]
    public async Task FireAlarmIndicators()
    {
        await Client.WaitAssertion(() =>
        {
            var uid = CSpawn("FireAlarm");
            var sprite = CComp<SpriteComponent>(uid);
            var appearance = Client.System<AppearanceSystem>();
            var sprites = Client.System<SpriteSystem>();
            var sensor = sprites.LayerMapGet(uid, "fireAlarmState");

            void Show(string level, AtmosAlarmType type, bool powered = true)
            {
                appearance.SetData(uid, AlertLevelDisplay.CurrentLevel, new ProtoId<AlertLevelPrototype>(level));
                appearance.SetData(uid, AlertLevelDisplay.Powered, powered);
                appearance.SetData(uid, PowerDeviceVisuals.Powered, powered);
                appearance.SetData(uid, AtmosMonitorVisuals.AlarmType, type);
                appearance.OnChangeData(uid, sprite);
            }

            Show("Green", AtmosAlarmType.Normal);
            var station = sprites.LayerMapGet(uid, AlertLevelDisplay.Layer);
            Assert.That(station, Is.Not.EqualTo(sensor));
            foreach (var (level, state) in new[]
            {
                ("Green", "fire_0"), ("Blue", "fire_1"), ("Red", "fire_2"), ("DeltaNuke", "fire_3"),
                ("Yellow", "fire_4"), ("Violet", "fire_5"), ("Gamma", "fire_6"),
            })
            {
                Show(level, AtmosAlarmType.Danger);
                Assert.That(sprites.LayerGetRsiState(uid, station).Name, Is.EqualTo(state), level);
                Assert.That(sprites.LayerGetRsiState(uid, sensor).Name, Is.EqualTo("alarm"), level);
            }

            Show("Yellow", AtmosAlarmType.Danger, false);
            Assert.That(sprites.TryGetLayer(uid, sensor, out var sensorLayer, false), Is.True);
            Assert.That(sprites.TryGetLayer(uid, station, out var stationLayer, false), Is.True);
            Assert.That(sensorLayer!.Visible, Is.False);
            Assert.That(stationLayer!.Visible, Is.False);
            Show("Yellow", AtmosAlarmType.Emagged);
            Assert.That(sensorLayer.Visible, Is.True);
            Assert.That(stationLayer.Visible, Is.True);
            Assert.That(sprites.LayerGetRsiState(uid, sensor).Name, Is.EqualTo("fire_emagged"));

            // Model a build without the optional states, without mutating the shared RSI cache.
            var rsi = sprite.BaseRSI!;
            var stock = new RSI(rsi.Size, rsi.Path);
            foreach (var name in new[] { "fire_0", "fire_1", "fire_2", "fire_3", "fire_emagged" })
                stock.AddState(rsi[name]);
            sprites.LayerSetRsi(uid, station, stock, "fire_0");
            sprites.LayerSetRsi(uid, sensor, stock, "fire_0");
            foreach (var (level, state) in new[] { ("Yellow", "fire_1"), ("Violet", "fire_1"), ("Gamma", "fire_0") })
            {
                Show(level, AtmosAlarmType.Danger);
                Assert.That(sprites.LayerGetRsiState(uid, station).Name, Is.EqualTo(state), level);
                Assert.That(sprites.LayerGetRsiState(uid, sensor).Name, Is.EqualTo("fire_2"), level);
            }
        });
    }
}
