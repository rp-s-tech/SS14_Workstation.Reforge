using Content.Client.DamageState;
using Content.Shared.Mobs.Components;
using Robust.Client.GameObjects;

namespace Content.Client.Dragon;

/// <summary>
/// The optional three-layer dragon RSI separates the glowing eyes from the translucent wings.
/// Both playable and dungeon dragons share the same damage layers.
/// </summary>
public sealed partial class DragonSpriteOverrideSystem : EntitySystem
{
    public const string EyeLayer = "DragonSpriteOverride.Eyes";
    private const string EyeState = "alive-eyes";
    private const string DragonRsi = "/Textures/Mobs/Aliens/Carps/dragon.rsi";

    [Dependency] private SpriteSystem _sprites = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MobStateComponent, AppearanceChangeEvent>(OnAppearanceChanged,
            after: [typeof(DamageStateVisualizerSystem)]);
    }

    private void OnAppearanceChanged(EntityUid uid, MobStateComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite is not { BaseRSI: { } rsi } sprite ||
            rsi.Path.CanonPath != DragonRsi ||
            !rsi.TryGetState(EyeState, out _) ||
            !_sprites.TryGetLayer((uid, sprite), DamageStateVisualLayers.Base, out var body, false) ||
            !_sprites.LayerMapTryGet((uid, sprite), DamageStateVisualLayers.BaseUnshaded, out var wings, false))
            return;

        if (!_sprites.LayerMapTryGet((uid, sprite), EyeLayer, out var eyes, false))
        {
            // The original two-layer RSI uses BaseUnshaded for the eyes. In the override
            // this layer contains wings in all three damage states, including the corpse.
            sprite.LayerSetShader(wings, null, null);
            eyes = _sprites.LayerMapReserve((uid, sprite), EyeLayer);
            _sprites.LayerSetRsiState((uid, sprite), eyes, EyeState);
            sprite.LayerSetShader(eyes, "unshaded");
        }

        // A newly spawned healthy mob can still be using its prototype defaults with
        // no MobStateVisuals.State entry. Read the actual layer after damage visuals run.
        var visible = body.Visible && body.State == "alive";
        _sprites.LayerSetVisible((uid, sprite), eyes, visible);

        // Hidden layers stop animating. Match the body again on revival or late replication.
        if (visible)
            _sprites.LayerSetAnimationTime((uid, sprite), eyes, body.AnimationTime);
    }
}
