using Robust.Client.GameObjects;

namespace Content.Client.Localizations;

/// <summary>Translate the artwork of static holograms and coloured banners at spawn.</summary>
public sealed partial class LocalizedSignSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprites = default!;

    public override void Initialize()
    {
        base.Initialize();
        EntityManager.EntityInitialized += OnEntityInitialized;
    }

    public override void Shutdown()
    {
        EntityManager.EntityInitialized -= OnEntityInitialized;
        base.Shutdown();
    }

    private void OnEntityInitialized(Entity<MetaDataComponent> ent)
    {
        if (!TryComp<SpriteComponent>(ent.Owner, out var sprite)
            || sprite.BaseRSI?.Path.CanonPath is not (
            "/Textures/Structures/Holo/holofan.rsi" or
            "/Textures/Structures/Holo/security.rsi" or
            "/Textures/Structures/Holo/wetfloor.rsi" or
            "/Textures/Structures/Wallmounts/posters.rsi" or
            "/Textures/Structures/Wallmounts/signs.rsi" or
            "/Textures/Structures/Decoration/banner.rsi"))
            return;

        foreach (var layer in sprite.LayerData)
        {
            if (layer.State.Name is not { } state)
                continue;
            var translated = LocalizedSprite.State(layer.ActualRsi, state);
            if (translated != state)
                _sprites.LayerSetRsiState(layer, translated);
        }
    }
}
