#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Atmos.Visuals;
using Content.Shared.Body;
using Content.Shared.Preferences;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.Clothing;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Inventory;
using Content.Shared.Power;
using Content.Shared.Toggleable;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed partial class SpriteOverrideEquipmentTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, PreloadClientResources = true };

    private void CheckMountedSprites()
    {
        var cache = Client.ResolveDependency<IResourceCache>();
        var groups = Path.GetFullPath("../../SpriteOverrides/groups", AppContext.BaseDirectory);
        if (!Directory.Exists(groups) && Environment.GetEnvironmentVariable("SS14_SPRITE_PILOT") != "1")
            return;

        void CheckFile(string path, JsonElement patch)
        {
            if (!patch.TryGetProperty("sha256", out var hash))
                return;
            using var stream = cache.ContentFileRead(path);
            Assert.That(Convert.ToHexStringLower(SHA256.HashData(stream)), Is.EqualTo(hash.GetString()), path);
        }

        foreach (var file in Directory.EnumerateFiles(groups, "*.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
            foreach (var entry in doc.RootElement.GetProperty("sprites").EnumerateArray())
            {
                var path = "/Textures/" + entry.GetProperty("path").GetString();
                if (!entry.TryGetProperty("states", out var states))
                {
                    CheckFile(path, entry);
                    continue;
                }

                var rsi = cache.GetResource<RSIResource>(path, useFallback: false).RSI;
                foreach (var state in states.EnumerateArray())
                {
                    var name = state.GetProperty("name").GetString()!;
                    var id = path + "/" + name + ".png";
                    Assert.That(rsi.TryGetState(name, out _), Is.True, id);
                    var expected = state.TryGetProperty("state", out var change) ? change : state.GetProperty("baseState");
                    var directions = expected.TryGetProperty("directions", out var count) ? count.GetInt32() : 1;
                    Assert.That(rsi[name].Icons, Has.Length.EqualTo(directions), id);
                    CheckFile(id, state);
                }
            }
        }
    }

    private RSI CheckRsi(EntityUid uid, string path, string state)
    {
        var sprite = CComp<SpriteComponent>(uid);
        var rsi = Client.ResolveDependency<IResourceCache>()
            .GetResource<RSIResource>($"/Textures/{path}.rsi", useFallback: false).RSI;
        Assert.That(sprite.BaseRSI, Is.SameAs(rsi), path);
        Assert.That(Client.System<SpriteSystem>().LayerGetRsiState(uid, 0).Name, Is.EqualTo(state), path);
        Assert.That(rsi.TryGetState(state, out _), Is.True, path);
        return rsi;
    }

    private void CheckLayer(EntityUid uid, int index, string state, bool visible)
    {
        var sprites = Client.System<SpriteSystem>();
        Assert.That(sprites.TryGetLayer(uid, index, out var layer, false), Is.True);
        Assert.That(sprites.LayerGetRsiState(uid, index).Name, Is.EqualTo(state));
        Assert.That(layer!.Visible, Is.EqualTo(visible), state);
    }

    private void CheckHands(EntityUid uid, RSI rsi, bool belt = false, bool flame = false)
    {
        var wearer = CSpawn(null);
        CEntMan.AddComponent<InventoryComponent>(wearer);
        foreach (var location in new[] { HandLocation.Left, HandLocation.Right })
        {
            var hand = new GetInhandVisualsEvent(wearer, location);
            CEntMan.EventBus.RaiseLocalEvent(uid, hand);
            var name = location == HandLocation.Left ? "inhand-left" : "inhand-right";
            Assert.That(hand.Layers.Exists(l => l.Item2.State == name && l.Item2.RsiPath == rsi.Path.ToString()), Is.True);
            Assert.That(rsi[name].Icons, Has.Length.EqualTo(4));
            Assert.That(hand.Layers.Exists(l => l.Item2.State == name + "-flame"), Is.EqualTo(flame));
            if (flame)
            {
                Assert.That(rsi[name + "-flame"].Icons, Has.Length.EqualTo(4));
                Assert.That(rsi[name + "-flame"].DelayCount, Is.EqualTo(3));
            }
        }

        if (!belt)
            return;
        var equipment = new GetEquipmentVisualsEvent(wearer, "belt");
        CEntMan.EventBus.RaiseLocalEvent(uid, equipment);
        Assert.That(equipment.Layers.Exists(l => l.Item2.State == "equipped-BELT"
            && l.Item2.RsiPath == rsi.Path.ToString()), Is.True);
        Assert.That(rsi["equipped-BELT"].Icons, Has.Length.EqualTo(4));
    }

    private void PreviewInventory()
    {
        var wearer = CSpawn("AppearanceMoth");
        Client.System<SharedVisualBodySystem>().ApplyProfileTo(wearer, HumanoidCharacterProfile.DefaultWithSpecies("Moth"));
        var inv = Client.System<InventorySystem>();
        var sprites = Client.System<SpriteSystem>();
        Assert.That(inv.TryEquip(wearer, CSpawn("ClothingShoesBootsMag"), "shoes", true, true), Is.True);
        Assert.That(inv.TryEquip(wearer, CSpawn("ClothingBackpack"), "back", true, true), Is.True);
        var wings = sprites.LayerMapGet(wearer, "MothWingsDefault-default");
        Assert.That(wings, Is.LessThan(sprites.LayerMapGet(wearer, "back-0")));
        CheckLayer(wearer, wings, "default", true);
    }

    [Test]
    public async Task EquipmentVisuals()
    {
        // Preloaded pairs cannot be pooled. Exercise all prototypes in one fresh client.
        await Client.WaitAssertion(() =>
        {
            CheckMountedSprites();
            DoorLights();
            PreviewInventory();
            LanguageAndSlots();
            SwabAndMagnetLayers();
            BagLayers("ChemBag", "Objects/Specific/Chemistry/chem_bag");
            BagLayers("PlantBag", "Objects/Specific/Hydroponics/Equipment/plant_bag");

            WelderLayers("Welder", "welder");
            WelderLayers("RefuelingWelder", "welder");
            WelderLayers("WelderMini", "welder_mini");
            WelderLayers("WelderIndustrial", "welder_industrial");
            WelderLayers("WelderIndustrialAdvanced", "welder_industrialadv");
            WelderLayers("WelderExperimental", "welder_experimental");

            MultitoolLayers();

            PainterLayers("SprayPainter");
            PainterLayers("SprayPainterEmpty");
            PainterLayers("SprayPainterBorg");
            PainterLayers("SprayPainterRecharging");

            OperatingTableLayer();

            ScrubberLayers();
            TankFillLayers("GenericTank", "generictank-1");
            TankFillLayers("WaterTank", "watertank-2");
        });
    }

    private void BagLayers(string prototype, string path)
    {
        var bag = CSpawn(prototype);
        CheckHands(bag, CheckRsi(bag, path, "icon"), belt: true);
    }

    private void WelderLayers(string prototype, string path)
    {
        var uid = CSpawn(prototype);
        var rsi = CheckRsi(uid, $"Objects/Tools/{path}", "icon");
        Assert.That(rsi["welder_flame"].Delays, Is.EqualTo(new[] { 0.2f, 0.1f }), prototype);
        if (prototype == "WelderExperimental")
            Assert.That(rsi["icon"].DelayCount, Is.EqualTo(4));

        var appearance = Client.System<AppearanceSystem>();
        foreach (var enabled in new[] { false, true, false })
        {
            appearance.SetData(uid, ToggleableVisuals.Enabled, enabled);
            appearance.OnChangeData(uid, CComp<SpriteComponent>(uid));
            CheckLayer(uid, 1, "welder_flame", enabled);
            CheckHands(uid, rsi, flame: enabled);
        }
    }

    private void MultitoolLayers()
    {
        var uid = CSpawn("Multitool");
        var rsi = CheckRsi(uid, "Objects/Tools/multitool", "icon");
        CheckLayer(uid, 1, "green-unlit", true);
        CheckHands(uid, rsi, belt: true);
        foreach (var color in new[] { "green", "yellow", "red" })
        {
            var state = rsi[color + "-unlit"];
            Assert.That(state.DelayCount, Is.EqualTo(color == "yellow" ? 2 : 4));
            Assert.That(state.AnimationLength, Is.EqualTo(0.4f).Within(0.001f));
        }
    }

    private void PainterLayers(string prototype)
    {
        var uid = CSpawn(prototype);
        CheckHands(uid, CheckRsi(uid, "Objects/Tools/spray_painter", "spray_painter"));
    }

    private void OperatingTableLayer()
    {
        var uid = CSpawn("OperatingTable");
        CheckRsi(uid, "Structures/Furniture/Tables/optable", "operating_table");
        CheckLayer(uid, 0, "operating_table", true);
    }

    private void TankFillLayers(string prototype, string body)
    {
        var uid = CSpawn(prototype);
        var rsi = CheckRsi(uid, "Structures/Storage/tanks", body);
        var appearance = Client.System<AppearanceSystem>();
        for (var level = 1; level <= 5; level++)
        {
            var state = $"{body}-{level}";
            Assert.That(rsi.TryGetState(state, out _), Is.True, state);
            appearance.SetData(uid, SolutionContainerVisuals.FillFraction, level / 5f);
            appearance.OnChangeData(uid, CComp<SpriteComponent>(uid));
            CheckLayer(uid, 1, state, true);
        }

        appearance.SetData(uid, SolutionContainerVisuals.FillFraction, 0f);
        appearance.OnChangeData(uid, CComp<SpriteComponent>(uid));
        CheckLayer(uid, 1, $"{body}-5", false);
        Assert.That(CComp<SolutionContainerVisualsComponent>(uid).FillBaseName, Is.EqualTo("watertank-2-"));
    }

    private void ScrubberLayers()
    {
        var uid = CSpawn("PortableScrubber");
        var rsi = CheckRsi(uid, "Structures/Piping/Atmospherics/Portable/portable_scrubber", "icon");
        Assert.That(rsi["icon-running"].DelayCount, Is.EqualTo(4));
        Assert.That(rsi["icon-running"].Delays, Is.EqualTo(rsi["unlit"].Delays));
        var appearance = Client.System<AppearanceSystem>();
        foreach (var (powered, running, full, draining) in new[]
        {
            (false, false, false, false), (true, false, false, false),
            (true, true, false, false), (true, false, true, false),
            (true, false, true, true), (false, false, false, false),
        })
        {
            appearance.SetData(uid, PowerDeviceVisuals.Powered, powered);
            appearance.SetData(uid, PortableScrubberVisuals.IsRunning, running);
            appearance.SetData(uid, PortableScrubberVisuals.IsFull, full);
            appearance.SetData(uid, PortableScrubberVisuals.IsDraining, draining);
            appearance.OnChangeData(uid, CComp<SpriteComponent>(uid));
            CheckLayer(uid, 0, running ? "icon-running" : "icon", true);
            CheckLayer(uid, 1, full ? "unlit-full" : "unlit", powered);
            CheckLayer(uid, 2, "draining", draining);
        }
    }
}
