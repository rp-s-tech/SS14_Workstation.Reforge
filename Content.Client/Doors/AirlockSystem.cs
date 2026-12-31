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

        var showBaseUnlit = false;
        var showBolted = false;
        var showEmergency = false;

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

        if (hasPower)
        {
            args.TryGetData<bool>(DoorVisuals.BoltLights, out var boltedVisible);
            showBolted = boltedVisible && (state == DoorState.Closed || openLights);

            args.TryGetData<bool>(DoorVisuals.EmergencyLights, out var emergencyVisible);
            showEmergency = emergencyVisible;

            if (!showBolted && !showEmergency)
            {
                if (state == DoorState.Closing || state == DoorState.Opening || state == DoorState.Denying || state == DoorState.Closed)
                    showBaseUnlit = true;

                if (state == DoorState.Open && ent.Comp.OpenUnlitVisible)
                    showBaseUnlit = true;

                args.TryGetData<bool>(DoorVisuals.ClosedLights, out var closedLightsVisible);
                if (state == DoorState.Closed && closedLightsVisible)
                    showBaseUnlit = true;
            }
        }

        _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseUnlit, showBaseUnlit);
        _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseBolted, showBolted);
        if (ent.Comp.EmergencyAccessLayer)
        {
            var isDoorIdle = state != DoorState.Open && state != DoorState.Opening && state != DoorState.Closing;
            _sprite.LayerSetVisible((ent, args.Sprite), DoorVisualLayers.BaseEmergencyAccess,
                showEmergency && (isDoorIdle || openLights) && !showBolted);
        }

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
