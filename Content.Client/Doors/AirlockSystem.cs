using Content.Client.Wires.Visualizers;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Power;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;

namespace Content.Client.Doors;

/// <inheritdoc/>
public sealed partial class AirlockSystem : SharedAirlockSystem
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IResourceCache _cache = default!;

    [Dependency] private EntityQuery<DoorComponent> _doorQuery;

    [SubscribeLocalEvent]
    private void OnComponentStartup(Entity<AirlockComponent> ent, ref ComponentStartup args)
    {
        // Has to be on component startup because we don't know what order components initialize in and running this before DoorComponent inits _will_ crash.
        if (!_doorQuery.TryComp(ent, out var door))
            return;

        // The vault panel and sparks use the standard sheet. Only the lights
        // follow its narrower, vertically moving door leaf.
        if (TryComp<SpriteComponent>(ent, out var sprite)
            && sprite.BaseRSI?.Path.ToString() == "/Textures/Structures/Doors/Airlocks/Standard/airlock-vault.rsi"
            && _cache.TryGetResource<RSIResource>("/Textures/Structures/Doors/Airlocks/Effects/airlock-effects-vault.rsi", out var vault))
        {
            foreach (var key in new[] { DoorVisualLayers.BaseUnlit, DoorVisualLayers.BaseBolted, DoorVisualLayers.BaseEmergencyAccess })
            {
                if (_sprite.TryGetLayer((ent.Owner, sprite), key, out var layer, false)
                    && layer.ActualRsi?.Path.CanonPath == "/Textures/Structures/Doors/Airlocks/Effects/airlock-effects.rsi"
                    && vault.RSI.TryGetState(layer.State, out _))
                    _sprite.LayerSetRsi(layer, vault.RSI);
            }
        }

        if (ent.Comp.OpenUnlitVisible) // Otherwise there are flashes of the fallback sprite between clicking on the door and the door closing animation starting.
        {
            door.OpenSpriteStates.Add((DoorVisualLayers.BaseUnlit, ent.Comp.OpenSpriteState));
            door.ClosedSpriteStates.Add((DoorVisualLayers.BaseUnlit, ent.Comp.ClosedSpriteState));
        }

        ((Animation)door.OpeningAnimation).AnimationTracks.Add(new AnimationTrackSpriteFlick
        {
            LayerKey = DoorVisualLayers.BaseUnlit,
            KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ent.Comp.OpeningSpriteState, 0f) },
        }
        );

        ((Animation)door.ClosingAnimation).AnimationTracks.Add(new AnimationTrackSpriteFlick
        {
            LayerKey = DoorVisualLayers.BaseUnlit,
            KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ent.Comp.ClosingSpriteState, 0f) },
        }
        );

        door.DenyingAnimation = new Animation
        {
            Length = TimeSpan.FromSeconds(ent.Comp.DenyAnimationTime),
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.BaseUnlit,
                    KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ent.Comp.DenySpriteState, 0f) },
                }
            }
        };

        if (!ent.Comp.AnimatePanel)
            return;

        door.OpenSpriteStates.Add((WiresVisualLayers.MaintenancePanel, null));
        door.ClosedSpriteStates.Add((WiresVisualLayers.MaintenancePanel, ent.Comp.OpenPanelSpriteState));

        ((Animation)door.OpeningAnimation).AnimationTracks.Add(new AnimationTrackSpriteFlick
        {
            LayerKey = WiresVisualLayers.MaintenancePanel,
            KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ent.Comp.OpeningPanelSpriteState, 0f) },
        });

        ((Animation)door.ClosingAnimation).AnimationTracks.Add(new AnimationTrackSpriteFlick
        {
            LayerKey = WiresVisualLayers.MaintenancePanel,
            KeyFrames = { new AnimationTrackSpriteFlick.KeyFrame(ent.Comp.ClosingPanelSpriteState, 0f) },
        });
    }

    [SubscribeLocalEvent]
    private void OnAppearanceChange(Entity<AirlockComponent> ent, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!args.TryGetData<DoorState>(DoorVisuals.State, out var state))
            state = DoorState.Closed;

        args.TryGetData<bool>(PowerDeviceVisuals.Powered, out var hasPower);

        // A windoor leaves its indicator on the opposite jamb while open.
        // Switch back on every transition, even if power is currently off.
        var openLights = false;
        if (ent.Comp.EmergencyAccessLayer && args.Sprite.BaseRSI is { } sheet
            && sheet.TryGetState("bolted_open_unlit", out _)
            && sheet.TryGetState("emergency_open_unlit", out _))
        {
            openLights = state == DoorState.Open;
            _sprite.LayerSetRsiState((ent.Owner, args.Sprite), DoorVisualLayers.BaseBolted,
                openLights ? "bolted_open_unlit" : "bolted_unlit");
            _sprite.LayerSetRsiState((ent.Owner, args.Sprite), DoorVisualLayers.BaseEmergencyAccess,
                openLights ? "emergency_open_unlit" : "emergency_unlit");
        }

        // A static indicator must only replace the access animation when it can be drawn.
        var showBolted = hasPower && (state == DoorState.Closed || openLights)
            && args.TryGetData<bool>(DoorVisuals.BoltLights, out var bolted) && bolted;
        var showEmergency = hasPower && !showBolted && ent.Comp.EmergencyAccessLayer
            && (state is DoorState.Closed or DoorState.Denying || openLights)
            && args.TryGetData<bool>(DoorVisuals.EmergencyLights, out var emergency) && emergency;
        var showBaseUnlit = hasPower && !showBolted && !showEmergency
            && (state is DoorState.Closing or DoorState.Opening or DoorState.Denying or DoorState.Closed
                || state == DoorState.Open && ent.Comp.OpenUnlitVisible);

        _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseUnlit, showBaseUnlit);
        _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseBolted, showBolted);
        if (ent.Comp.EmergencyAccessLayer)
            _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseEmergencyAccess, showEmergency);

        if (ent.Comp.OpenUnlitVisible)
        {
            switch (state)
            {
                case DoorState.Open:
                    _sprite.LayerSetRsiState((ent, args.Sprite), DoorVisualLayers.BaseUnlit, ent.Comp.OpenSpriteState);
                    break;
                case DoorState.Closed:
                    _sprite.LayerSetRsiState((ent, args.Sprite), DoorVisualLayers.BaseUnlit, ent.Comp.ClosedSpriteState);
                    break;
            }
        }
    }
}
