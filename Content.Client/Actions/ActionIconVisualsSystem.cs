using Content.Client.Localizations;
using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Utility;

namespace Content.Client.Actions;

public sealed partial class ActionIconVisualsSystem : VisualizerSystem<ActionComponent>
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ActionComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<ActionComponent> ent, ref ComponentStartup args)
    {
        if (!LocalizedSprite.IsRussian || !TryComp<SpriteComponent>(ent.Owner, out var sprite))
            return;

        // Static actions may have separate default and toggled layers without a DynamicIcon.
        foreach (var layer in sprite.LayerData)
        {
            if (layer.ActualRsi is not { } rsi || layer.State.Name is not { } state)
                continue;

            var icon = new SpriteSpecifier.Rsi(rsi.Path, state);
            var localized = SpriteSystem.Localize(icon);
            if (!icon.Equals(localized))
                SpriteSystem.LayerSetSprite(layer, localized);
        }
    }

    /// <inheritdoc/>
    protected override void OnAppearanceChange(EntityUid uid, ActionComponent comp, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (args.TryGetData<SpriteSpecifier>(ActionState.DynamicIcon, out var icon))
        {
            if (icon is SpriteSpecifier.EntityPrototype)
                SpriteSystem.LayerSetTexture((uid, args.Sprite), ActionVisuals.Icon, SpriteSystem.Frame0(icon));
            else
                SpriteSystem.LayerSetSprite((uid, args.Sprite), ActionVisuals.Icon, SpriteSystem.Localize(icon));
        }

        if (args.TryGetData<Color>(ActionState.Color, out var color))
        {
            SpriteSystem.LayerSetColor((uid, args.Sprite), ActionVisuals.Icon, color);

            if (SpriteSystem.LayerExists((uid, args.Sprite), ActionVisuals.IconToggled))
                SpriteSystem.LayerSetColor((uid, args.Sprite), ActionVisuals.IconToggled, color);
        }
    }
}
