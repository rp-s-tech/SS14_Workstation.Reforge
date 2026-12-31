using Content.Client.Toggleable;
using Content.Shared.Clothing;
using Content.Shared.Item;
using Content.Shared.Ninja.Components;
using Content.Shared.Toggleable;
using Robust.Client.GameObjects;

namespace Content.Client.Clothing.Systems;

/// <summary>
/// Uses the optional indicator masks from SpriteOverrides without changing the ninja's equipment or powers.
/// </summary>
public sealed partial class NinjaEquipmentGlowSystem : EntitySystem
{
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private SharedItemSystem _items = default!;

    private const string GloveMask = "green-equipped-HAND-unshaded";
    private const string ShoeMask = "equipped-FEET-unshaded";
    private const string SuitMask = "equipped-OUTERCLOTHING-unshaded";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NinjaGlovesComponent, AppearanceChangeEvent>(OnGloveAppearance);
        SubscribeLocalEvent<NinjaGlovesComponent, GetEquipmentVisualsEvent>(OnGloveVisuals,
            after: [typeof(ClientClothingSystem), typeof(ToggleableVisualsSystem)]);
        SubscribeLocalEvent<MagbootsComponent, GetEquipmentVisualsEvent>(OnShoeVisuals,
            after: [typeof(ClientClothingSystem), typeof(ToggleableVisualsSystem)]);
        SubscribeLocalEvent<NinjaSuitComponent, GetEquipmentVisualsEvent>(OnSuitVisuals,
            after: [typeof(ClientClothingSystem), typeof(ToggleableVisualsSystem)]);
    }

    private void OnGloveAppearance(Entity<NinjaGlovesComponent> ent, ref AppearanceChangeEvent args)
    {
        // The gloves toggle the item's icon, but have no ToggleableVisuals component to refresh the wearer.
        if (args.Sprite?.BaseRSI?.TryGetState(GloveMask, out _) == true)
            _items.VisualsChanged(ent);
    }

    private void OnGloveVisuals(EntityUid uid, NinjaGlovesComponent component, GetEquipmentVisualsEvent args)
    {
        if (args.Slot != "gloves" || !TryComp(uid, out AppearanceComponent? appearance) ||
            !_appearance.TryGetData<bool>(uid, ToggleableVisuals.Enabled, out var enabled, appearance) || !enabled)
            return;

        AddMask(uid, args, "/Textures/Clothing/Hands/Gloves/spaceninja.rsi", "equipped-HAND", GloveMask);
    }

    private void OnShoeVisuals(EntityUid uid, MagbootsComponent component, GetEquipmentVisualsEvent args)
    {
        // Space ninja shoes have permanent magnetic traction.
        if (args.Slot == "shoes")
            AddMask(uid, args, "/Textures/Clothing/Shoes/Specific/spaceninja.rsi", "equipped-FEET", ShoeMask);
    }

    private void OnSuitVisuals(EntityUid uid, NinjaSuitComponent component, GetEquipmentVisualsEvent args)
    {
        // Keep the mask on the wearer's sprite so that the stealth post-shader applies to it too.
        if (args.Slot == "outerClothing")
            AddMask(uid, args, "/Textures/Clothing/OuterClothing/Suits/spaceninja.rsi", "equipped-OUTERCLOTHING", SuitMask);
    }

    private void AddMask(EntityUid uid, GetEquipmentVisualsEvent args, string path, string state, string mask)
    {
        if (!TryComp(uid, out SpriteComponent? sprite) || sprite.BaseRSI is not { } rsi ||
            rsi.Path.ToString() != path || !rsi.TryGetState(mask, out _))
            return;

        var key = $"{args.Slot}-ninja-indicator";
        PrototypeLayerData? source = null;
        foreach (var (layerKey, layer) in args.Layers)
        {
            if (layerKey == key || layer.State == mask)
                return;

            // The Vox pressure cover leaves the standard suit's indicator pixels intact.
            var matches = layer.State == state || mask == SuitMask && layer.State == "equipped-OUTERCLOTHING-vox";
            if (matches && layer.RsiPath == path && layer.Visible != false)
                source = layer;
        }

        if (source == null)
            return;

        args.Layers.Add((key, new PrototypeLayerData
        {
            RsiPath = path,
            State = mask,
            Shader = "unshaded",
            Scale = source.Scale,
            Offset = source.Offset,
            Rotation = source.Rotation,
        }));
    }
}
