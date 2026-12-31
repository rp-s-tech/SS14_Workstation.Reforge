#nullable enable
using Content.Client.Botany;
using Content.Client.Inventory;
using Content.Shared.Hands;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Robust.Client.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Sprite;

public sealed partial class SpriteOverrideEquipmentTest
{
    private void SwabAndMagnetLayers()
    {
        var swab = CSpawn("DiseaseSwab");
        var swabRsi = CheckRsi(swab, "Objects/Specific/Medical/mouth_swab", "icon");
        var pollen = Client.System<BotanySwabVisualsSystem>();
        pollen.SetPollen(swab, true);
        CheckLayer(swab, 0, swabRsi.TryGetState("green_swab", out _) ? "green_swab" : "icon", true);
        pollen.SetPollen(swab, false);
        CheckLayer(swab, 0, "icon", true);

        var wearer = CSpawn(null);
        CEntMan.AddComponent<SpriteComponent>(wearer);
        CEntMan.AddComponent<InventorySlotsComponent>(wearer);
        CEntMan.AddComponent<InventoryComponent>(wearer);
        var inventory = Client.System<ClientInventorySystem>();
        Assert.That(inventory.TryGetSlotContainer(wearer, "belt", out var belt, out var slot), Is.True);
        Assert.That(inventory.TryGetSlot(wearer, "head", out var other), Is.True);

        foreach (var (id, path, handheld) in new[]
                 {
                     ("OreBag", "ore_bag", false),
                     ("MaterialBag", "ore_bag", false),
                     ("OreBagOfHolding", "ore_bag_holding", false),
                     ("BorgOreBag", "ore_bag", true),
                     ("BorgOreBagOfHolding", "ore_bag_holding", true),
                 })
        {
            var uid = CSpawn(id);
            var rsi = CheckRsi(uid, $"Objects/Specific/Mining/{path}", "icon");
            var active = rsi.TryGetState("orebag_on", out _) ? "orebag_on" : "icon";
            CEntMan.EventBus.RaiseLocalEvent(uid, new HandSelectedEvent(wearer));
            CheckLayer(uid, 0, handheld ? active : "icon", true);
            CEntMan.EventBus.RaiseLocalEvent(uid, new HandDeselectedEvent(wearer));
            CheckLayer(uid, 0, "icon", true);
            CEntMan.EventBus.RaiseLocalEvent(uid, new GotEquippedEvent(wearer, uid, other!));
            CheckLayer(uid, 0, "icon", true);
            CEntMan.EventBus.RaiseLocalEvent(uid, new GotEquippedEvent(wearer, uid, slot!));
            CheckLayer(uid, 0, handheld ? "icon" : active, true);
            CEntMan.EventBus.RaiseLocalEvent(uid, new EntGotRemovedFromContainerMessage(uid, belt!));
            CheckLayer(uid, 0, "icon", true);
        }
    }
}
