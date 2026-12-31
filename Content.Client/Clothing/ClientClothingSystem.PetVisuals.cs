using Content.Shared.Inventory;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;
using Robust.Shared.GameObjects;

namespace Content.Client.Clothing;

public sealed partial class ClientClothingSystem
{
    // Both pets use the hamster inventory. A fitted state already includes the body offset.
    private bool TryApplyPetVisual(string slot, InventoryComponent inventory, SpriteComponent wearer, PrototypeLayerData layer)
    {
        if (inventory.SpeciesId != "hamster" || layer.RsiPath == null)
            return false;

        var state = (slot, layer.State, wearer.BaseRSI?.Path.ToString()) switch
        {
            ("neck", "equipped-NECK-hamster" or "equipped-NECK", "/Textures/Mobs/Animals/Insects/mothroach/mothroach.rsi")
                => "equipped-NECK-mothroach",
            ("mask", "equipped-MASK-hamster" or "equipped-MASK", "/Textures/Mobs/Pets/hamlet.rsi")
                => "equipped-MASK-hamlet",
            _ => null,
        };

        if (state == null || !_cache.TryGetResource<RSIResource>(layer.RsiPath, out var item) ||
            !item.RSI.TryGetState(state, out _))
            return false;

        layer.State = state;
        return true;
    }
}
