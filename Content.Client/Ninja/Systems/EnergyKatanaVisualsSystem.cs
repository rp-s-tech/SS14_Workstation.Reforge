using Content.Client.Items.Systems;
using Content.Shared.Hands;
using Content.Shared.Item;
using Robust.Client.GameObjects;

namespace Content.Client.Ninja.Systems;

/// <summary>
/// Adds the optional light pass of the ninja katana above its normal sprite.
/// Leave upstream visuals alone if they already supply their own layers.
/// </summary>
public sealed partial class EnergyKatanaVisualsSystem : EntitySystem
{
    private const string KatanaRsi = "/Textures/Objects/Weapons/Melee/energykatana.rsi";

    [Dependency] private SpriteSystem _sprites = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<BindItemOnEquipComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<BindItemOnEquipComponent, GetInhandVisualsEvent>(OnGetVisuals,
            after: [typeof(ItemSystem)]);
    }

    private void OnStartup(Entity<BindItemOnEquipComponent> ent, ref ComponentStartup args)
    {
        if (!TryComp<SpriteComponent>(ent, out var sprite)
            || sprite.BaseRSI is not { } rsi
            || rsi.Path.CanonPath != KatanaRsi
            || sprite.LayerData.Count != 1
            || !sprite.LayerData[0].Visible
            || sprite.LayerData[0].State.Name != "icon"
            || !rsi.TryGetState("icon-unshaded", out _))
            return;

        _sprites.AddLayer((ent.Owner, sprite), new PrototypeLayerData
        {
            State = "icon-unshaded",
            Shader = SpriteSystem.UnshadedId.Id,
        }, 1);
    }

    private void OnGetVisuals(EntityUid uid, BindItemOnEquipComponent component, GetInhandVisualsEvent args)
    {
        if (args.Layers.Count != 1)
            return;

        var (_, layer) = args.Layers[0];
        if (layer.RsiPath != KatanaRsi || layer.Visible == false || layer.State is not ("inhand-left" or "inhand-right"))
            return;

        var glow = layer.State + "-unshaded";
        if (!TryComp<SpriteComponent>(uid, out var sprite)
            || sprite.BaseRSI is not { } rsi
            || rsi.Path.CanonPath != KatanaRsi
            || !rsi.TryGetState(glow, out _))
            return;

        args.Layers.Add((glow, new PrototypeLayerData
        {
            State = glow,
            RsiPath = KatanaRsi,
            Shader = SpriteSystem.UnshadedId.Id,
        }));
    }
}
