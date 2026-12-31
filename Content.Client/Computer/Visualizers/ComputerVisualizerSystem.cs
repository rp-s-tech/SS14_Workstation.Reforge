using Content.Client.Wires.Visualizers;
using Content.Shared.Computer;
using Content.Shared.Shuttles.Components;
using Robust.Client.GameObjects;

namespace Content.Client.Computer.Visualizers;

/// <summary>
/// A visualizer used to draw the different states of computers.
/// </summary>
/// <remarks>
/// Helps reduce YAML redundancy in computer sprite definitions.
/// </remarks>
/// <seealso cref="ComputerVisualsComponent"/>
public sealed partial class ComputerVisualizerSystem : VisualizerSystem<ComputerVisualsComponent>
{
    [Dependency] private EntityQuery<SpriteComponent> _spriteQuery;

    protected override void OnAppearanceChange(EntityUid uid,
        ComputerVisualsComponent comp,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null
            || !args.TryGetData<bool>(ComputerVisuals.Powered, out var powered))
            return;

        // Need to get the index first because the mapped LayerSetShader doesn't accept null shader instances.
        if (SpriteSystem.LayerMapTryGet((uid, args.Sprite), ComputerVisualLayers.Screen, out var screenLayer, logMissing: false))
        {
            SpriteSystem.LayerSetVisible((uid, args.Sprite), screenLayer, powered);
            SetLayerShader(args.Sprite, screenLayer, powered);
        }

        if (SpriteSystem.LayerMapTryGet((uid, args.Sprite), ComputerVisualLayers.Keys, out var keysLayer, logMissing: false))
        {
            SetLayerShader(args.Sprite, keysLayer, powered);
        }
    }

    /// <summary>
    /// Sets up the sprite from this component's state. Exists to reduce computer sprite boilerplate.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnComponentStartup(Entity<ComputerVisualsComponent> ent, ref ComponentStartup args)
    {
        if (!_spriteQuery.TryComp(ent, out var sprite))
            return;

        Entity<SpriteComponent?> spriteEnt = (ent, sprite);

        // The evacuation console uses a single keyboard image, including the keys.
        // Keep the prototype layout if it was customized or the optional set is incomplete.
        const string screen = "emergencyshuttle";
        const string keyboard = "emergencyshuttle_key";
        const string panel = "emergencyshuttle_panel";
        var emergency = HasComp<EmergencyShuttleConsoleComponent>(ent)
                        && ent.Comp is
                        {
                            StateFrame: "computer",
                            StateScreen: "generic",
                            StateKeyboard: "generic_keyboard",
                            StateKeys: "generic_keys",
                            StatePanel: "generic_panel_open"
                        }
                        && sprite.BaseRSI is { } rsi
                        && rsi.TryGetState(screen, out _)
                        && rsi.TryGetState(keyboard, out _)
                        && rsi.TryGetState(panel, out _);

        TrySetLayerState(spriteEnt, ComputerVisualLayers.Frame, ent.Comp.StateFrame);
        TrySetLayerState(spriteEnt, ComputerVisualLayers.Keyboard, emergency ? keyboard : ent.Comp.StateKeyboard);
        TrySetLayerState(spriteEnt, ComputerVisualLayers.Keys, emergency ? null : ent.Comp.StateKeys);
        TrySetLayerState(spriteEnt, ComputerVisualLayers.Screen, emergency ? screen : ent.Comp.StateScreen);
        TrySetLayerState(spriteEnt, WiresVisualLayers.MaintenancePanel, emergency ? panel : ent.Comp.StatePanel);
    }

    private void TrySetLayerState(Entity<SpriteComponent?> ent, Enum key, string? state)
    {
        if (SpriteSystem.LayerMapTryGet(ent, key, out var layerIndex, logMissing: state != null))
            SpriteSystem.LayerSetRsiState(ent, layerIndex, state);
    }

    private void SetLayerShader(SpriteComponent sprite, int layerIndex, bool unshaded)
    {
        if (unshaded)
            sprite.LayerSetShader(layerIndex, SpriteSystem.UnshadedId);
        else
            sprite.LayerSetShader(layerIndex, null, null);
    }
}

/// <summary>
/// The set of visual layers used for computer visualizations.
/// </summary>
public enum ComputerVisualLayers : byte
{
    Frame,
    Keyboard,
    Keys,
    Screen
}
