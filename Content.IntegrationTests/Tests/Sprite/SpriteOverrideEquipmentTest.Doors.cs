#nullable enable
using System.Globalization;
using Content.Client.Localizations;
using Content.Shared.Clothing;
using Content.Client.Computer.Visualizers;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Power;
using Robust.Client.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed partial class SpriteOverrideEquipmentTest
{
    private void DoorLights()
    {
        var sprites = Client.System<SpriteSystem>();
        var appearance = Client.System<AppearanceSystem>();
        foreach (var prototype in new[] { "Firelock", "FirelockGlass", "FirelockEdge" })
        {
            var uid = CSpawn(prototype);
            var pressure = sprites.LayerMapGet(uid, FirelockVisualLayersPressure.Base);
            var temperature = sprites.LayerMapGet(uid, FirelockVisualLayersTemperature.Base);
            appearance.SetData(uid, FirelockVisuals.PressureWarning, true);
            appearance.SetData(uid, FirelockVisuals.TemperatureWarning, true);
            appearance.SetData(uid, DoorVisuals.ClosedLights, true);
            foreach (var powered in new[] { true, false })
            foreach (var bolted in new[] { true, false })
            foreach (var state in new[] { DoorState.Closed, DoorState.Opening, DoorState.Open, DoorState.Closing, DoorState.Closed })
            {
                appearance.SetData(uid, PowerDeviceVisuals.Powered, powered);
                appearance.SetData(uid, DoorVisuals.BoltLights, bolted);
                appearance.SetData(uid, DoorVisuals.State, state);
                appearance.OnChangeData(uid, CComp<SpriteComponent>(uid));
                var warning = powered && state == DoorState.Closed;
                CheckLayer(uid, pressure, "pressure_unlit", warning);
                CheckLayer(uid, temperature, "temperature_unlit", warning);
                if (prototype == "FirelockEdge")
                    continue;

                CheckLayer(uid, sprites.LayerMapGet(uid, DoorVisualLayers.BaseBolted), "bolted_unlit", warning && bolted);
                var light = sprites.LayerMapGet(uid, DoorVisualLayers.BaseUnlit);
                Assert.That(sprites.TryGetLayer(uid, light, out var layer, false), Is.True);
                Assert.That(layer!.Visible, Is.EqualTo(powered && state != DoorState.Open && !(warning && bolted)),
                    $"{prototype} {state} powered={powered} bolted={bolted}");
            }
        }

        foreach (var prototype in new[] { "Windoor", "WindoorPlasma", "WindoorUranium", "Airlock", "HighSecDoor" })
        {
            var uid = CSpawn(prototype);
            var sprite = CComp<SpriteComponent>(uid);
            var windoor = prototype.StartsWith("Windoor", StringComparison.Ordinal);
            var bolt = sprites.LayerMapGet(uid, DoorVisualLayers.BaseBolted);
            var emergency = sprites.LayerMapGet(uid, DoorVisualLayers.BaseEmergencyAccess);
            void Show(DoorState state, bool powered, bool locked)
            {
                appearance.SetData(uid, DoorVisuals.State, state);
                appearance.SetData(uid, PowerDeviceVisuals.Powered, powered);
                appearance.SetData(uid, DoorVisuals.BoltLights, locked);
                appearance.SetData(uid, DoorVisuals.EmergencyLights, true);
                appearance.OnChangeData(uid, sprite);
            }

            var access = sprites.LayerMapGet(uid, DoorVisualLayers.BaseUnlit);
            foreach (var state in new[] { DoorState.Opening, DoorState.Closing })
            {
                foreach (var powered in new[] { true, false })
                {
                    Show(state, powered, false);
                    Assert.That(sprites.TryGetLayer(uid, access, out var layer, false), Is.True);
                    Assert.That(layer!.Visible, Is.EqualTo(powered), $"{prototype} {state} powered={powered}");
                    CheckLayer(uid, bolt, "bolted_unlit", false);
                    CheckLayer(uid, emergency, "emergency_unlit", false);
                }
            }

            Show(DoorState.Open, true, true);
            CheckLayer(uid, bolt, windoor ? "bolted_open_unlit" : "bolted_unlit", windoor);
            CheckLayer(uid, emergency, windoor ? "emergency_open_unlit" : "emergency_unlit", false);
            Show(DoorState.Open, true, false);
            CheckLayer(uid, emergency, windoor ? "emergency_open_unlit" : "emergency_unlit", windoor);
            Show(DoorState.Open, false, false);
            CheckLayer(uid, emergency, windoor ? "emergency_open_unlit" : "emergency_unlit", false);
            Show(DoorState.Closed, true, true);
            CheckLayer(uid, bolt, "bolted_unlit", true);
            CheckLayer(uid, emergency, "emergency_unlit", false);
            Show(DoorState.Closed, true, false);
            CheckLayer(uid, bolt, "bolted_unlit", false);
            CheckLayer(uid, emergency, "emergency_unlit", true);
            if (!windoor)
            {
                var sheet = prototype == "HighSecDoor" ? "airlock-effects-vault.rsi" : "airlock-effects.rsi";
                foreach (var index in new[] { bolt, emergency, sprites.LayerMapGet(uid, DoorVisualLayers.BaseUnlit) })
                    Assert.That(sprites.LayerGetEffectiveRsi(uid, index)?.Path.CanonPath, Does.EndWith("/" + sheet), prototype);
            }
        }
    }

    private void LanguageAndSlots()
    {
        var sprites = Client.System<SpriteSystem>();
        var loc = Client.ResolveDependency<ILocalizationManager>();
        var previous = loc.DefaultCulture;
        try
        {
            foreach (var culture in new[] { "ru-RU", "en-US" })
            {
                loc.SetCulture(CultureInfo.GetCultureInfo(culture));
                var suffix = culture == "ru-RU" ? "-ru" : "";
                CheckLayer(CSpawn("ActionMechEject"), 0, "mech_eject" + suffix, true);
                var follow = CSpawn("ActionRatKingOrderFollow");
                CheckLayer(follow, 0, "followOff" + suffix, true);
                CheckLayer(follow, 1, "follow" + suffix, false);
                CheckLayer(CSpawn("BannerBlue"), 0, "banner-blue" + suffix, true);
                CheckLayer(CSpawn("HolosignWetFloor"), 0, "icon" + suffix, true);
                var decal = new SpriteSpecifier.Rsi(new ResPath("Decals/markings.rsi"), "caution");
                Assert.That(((SpriteSpecifier.Rsi)sprites.Localize(decal)).RsiState, Is.EqualTo("caution" + suffix));
                Assert.That(decal.RsiState, Is.EqualTo("caution"));
                const string hand = "Interface/Default/Slots/hand_l";
                Assert.That(LocalizedSprite.Texture(new ResPath(hand + ".png")).CanonPath, Is.EqualTo(hand + suffix + ".png"));
                Assert.That(LocalizedSprite.Texture(new ResPath("no-variant.png")).CanonPath, Is.EqualTo("no-variant.png"));
            }
        }
        finally
        {
            loc.DefaultCulture = previous;
        }

        var console = CSpawn("ComputerEmergencyShuttle");
        var screen = sprites.LayerMapGet(console, ComputerVisualLayers.Screen);
        Assert.That(sprites.LayerGetRsiState(console, screen).Name, Is.EqualTo("emergencyshuttle"));
        var gun = CSpawn("WeaponDisablerSMG");
        var wearer = CSpawn(null);
        CEntMan.AddComponent<Content.Shared.Inventory.InventoryComponent>(wearer);
        foreach (var (slot, expected) in new[] { ("back", "equipped-BACKPACK"), ("suitstorage", "equipped-SUITSTORAGE") })
        {
            var equipment = new GetEquipmentVisualsEvent(wearer, slot);
            CEntMan.EventBus.RaiseLocalEvent(gun, equipment);
            Assert.That(equipment.Layers.Exists(l => l.Item2.State == expected), Is.True, expected);
        }
    }
}
