using Content.Shared.Botany.Items.Components;
using Robust.Client.GameObjects;

namespace Content.Client.Botany;

/// <summary>
/// Marks collected pollen on swabs whose RSI includes a stained tip.
/// </summary>
public sealed partial class BotanySwabVisualsSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprites = default!;

    [SubscribeLocalEvent]
    private void OnStartup(Entity<BotanySwabComponent> ent, ref ComponentStartup args)
    {
        SetPollen(ent.Owner, ent.Comp.PlantData != null);
    }

    [SubscribeLocalEvent]
    private void OnSwabState(Entity<BotanySwabComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        SetPollen(ent.Owner, ent.Comp.PlantData != null);
    }

    internal void SetPollen(EntityUid uid, bool sampled)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite)
            || sprite.BaseRSI?.TryGetState("green_swab", out _) != true
            || !_sprites.TryGetLayer(uid, 0, out var layer, false)
            || layer.State.Name is not ("icon" or "green_swab"))
            return;

        _sprites.LayerSetRsiState((uid, sprite), 0, sampled ? "green_swab" : "icon");
    }
}
