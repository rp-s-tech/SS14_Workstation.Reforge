using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.SprayPainter.Prototypes;
using Content.Client.Wires.Visualizers;
using Content.Shared.Tools.Components;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;

namespace Content.Client.Doors;

/// <inheritdoc/>
public sealed partial class DoorSystem : SharedDoorSystem
{
    [Dependency] private AnimationPlayerSystem _animationSystem = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const string AirlockRoot = "/Textures/Structures/Doors/Airlocks/";

    [SubscribeLocalEvent]
    private void OnAirlockSpriteStartup(Entity<DoorComponent> ent, ref ComponentStartup args)
    {
        if (TryComp<SpriteComponent>(ent, out var sprite))
            BindAirlockLayers((ent.Owner, sprite));
    }

    private void BindAirlockLayers(Entity<SpriteComponent> sprite)
    {
        // Exo and docking doors still need the original four-direction panels and sparks.
        if (sprite.Comp.BaseRSI is not { } body ||
            !body.Path.CanonPath.StartsWith(AirlockRoot, StringComparison.Ordinal) ||
            !body.TryGetState("closed", out var state) || state.Icons.Length != 1)
            return;

        _sprite.SetSnapCardinals(sprite.AsNullable(), true);
        var suffix = body.Path.Filename switch
        {
            "airlock-vault.rsi" => "-vault",
            "airlock-external.rsi" => "-external",
            "firelock-base.rsi" => "-firelock",
            "service-freezer.rsi" => "-freezer",
            _ => "",
        };

        // Resolve again after repainting. Some finishes carry their own effects.
        var standard = _cache.GetResource<RSIResource>(AirlockRoot + "Standard/airlock-base.rsi").RSI;
        var effects = body.TryGetState("opening_unlit", out _) ? body : suffix == "" ? standard
            : _cache.GetResource<RSIResource>($"{AirlockRoot}Effects/airlock-effects{suffix}.rsi").RSI;
        Bind(DoorVisualLayers.BaseUnlit, effects);
        Bind(DoorVisualLayers.BaseBolted, effects);
        Bind(DoorVisualLayers.BaseEmergencyAccess, effects);
        Bind(WeldableLayers.BaseWelded, effects);
        Bind(WiresVisualLayers.MaintenancePanel, effects.TryGetState("panel_open", out _) ? effects : standard);
        Bind(DoorVisualLayers.BaseEmagging, effects.TryGetState("sparks", out _) ? effects : standard);

        void Bind(Enum key, RSI sheet)
        {
            if (_sprite.TryGetLayer(sprite.AsNullable(), key, out var layer, false) &&
                layer.ActualRsi != sheet && sheet.TryGetState(layer.State, out _))
                _sprite.LayerSetRsi(layer, sheet);
        }
    }

    /// <inheritdoc/>
    protected override void OnComponentInit(Entity<DoorComponent> ent, ref ComponentInit args)
    {
        // Base call deferred until end of function.
        var comp = ent.Comp;
        comp.OpenSpriteStates = new(2);
        comp.ClosedSpriteStates = new(2);

        comp.OpenSpriteStates.Add((DoorVisualLayers.Base, comp.OpenSpriteState));
        comp.ClosedSpriteStates.Add((DoorVisualLayers.Base, comp.ClosedSpriteState));

        comp.OpeningAnimation = new Animation
        {
            Length = comp.OpeningAnimationTime,
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.Base,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.OpeningSpriteState, 0f),
                    },
                },
            },
        };

        comp.ClosingAnimation = new Animation
        {
            Length = comp.ClosingAnimationTime,
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.Base,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.ClosingSpriteState, 0f),
                    },
                },
            },
        };

        comp.EmaggingAnimation = new Animation
        {
            Length = comp.EmaggingAnimationTime,
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.BaseEmagging,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.EmaggingSpriteState, 0f),
                    },
                },
            },
        };

        base.OnComponentInit(ent, ref args);
    }

    [SubscribeLocalEvent]
    private void OnAnimationCompleted(Entity<DoorComponent> ent, ref AnimationCompletedEvent args)
    {
        if (args.Key != DoorComponent.OpenKey && args.Key != DoorComponent.CloseKey)
            return;

        if (!TryComp<SpriteComponent>(ent, out var sprite))
            return;

        switch (ent.Comp.State)
        {
            case DoorState.Open:

                foreach (var (layer, layerState) in ent.Comp.OpenSpriteStates)
                {
                    _sprite.LayerSetRsiState((ent.Owner, sprite), layer, layerState);
                }

                break;
            case DoorState.Closed:

                foreach (var (layer, layerState) in ent.Comp.ClosedSpriteStates)
                {
                    _sprite.LayerSetRsiState((ent.Owner, sprite), layer, layerState);
                }

                break;
        }
    }

    [SubscribeLocalEvent]
    private void OnAppearanceChange(Entity<DoorComponent> entity, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!args.TryGetData<DoorState>(DoorVisuals.State, out var state))
            state = DoorState.Closed;

        if (args.TryGetData<string>(PaintableVisuals.Prototype, out var prototype))
            UpdateSpriteLayers((entity.Owner, args.Sprite), prototype);

        if (_sprite.LayerMapTryGet(entity.Owner, DoorVisualLayers.BaseEmagging, out var emaggingLayer, logMissing: false))
            _sprite.LayerSetVisible(entity.Owner, emaggingLayer, state == DoorState.Emagging);

        UpdateAppearanceForDoorState(entity, args.Sprite, state);
    }

    private void UpdateAppearanceForDoorState(Entity<DoorComponent> entity, SpriteComponent sprite, DoorState state)
    {
        _sprite.SetDrawDepth((entity.Owner, sprite), state is DoorState.Open ? entity.Comp.OpenDrawDepth : entity.Comp.ClosedDrawDepth);

        switch (state)
        {
            case DoorState.Open:
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
                {
                    _animationSystem.Stop(entity, null, DoorComponent.CloseKey);
                    _animationSystem.Play(entity, (Animation)entity.Comp.OpeningAnimation, DoorComponent.OpenKey);
                }

                foreach (var (layer, layerState) in entity.Comp.OpenSpriteStates)
                {
                    // Allow animations to play while it's open (e.g., pinion);
                    // the animation unsets this so we gotta set it again.
                    _sprite.LayerSetAutoAnimated((entity.Owner, sprite), layer, true);
                    _sprite.LayerSetRsiState((entity.Owner, sprite), layer, layerState);
                }

                return;
            case DoorState.Closed:
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
                {
                    _animationSystem.Stop(entity, null, DoorComponent.OpenKey);
                    _animationSystem.Play(entity, (Animation)entity.Comp.ClosingAnimation, DoorComponent.CloseKey);
                }

                foreach (var (layer, layerState) in entity.Comp.ClosedSpriteStates)
                {
                    _sprite.LayerSetAutoAnimated((entity.Owner, sprite), layer, true);
                    _sprite.LayerSetRsiState((entity.Owner, sprite), layer, layerState);
                }

                return;
            case DoorState.Opening:
                if (entity.Comp.OpeningAnimationTime == TimeSpan.Zero)
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.OpeningAnimation, DoorComponent.OpenKey);

                return;
            case DoorState.Closing:
                if (entity.Comp.ClosingAnimationTime == TimeSpan.Zero)
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.ClosingAnimation, DoorComponent.CloseKey);

                return;
            case DoorState.Denying:
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.DenyKey))
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.DenyingAnimation, DoorComponent.DenyKey);

                return;
            case DoorState.Emagging:
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.EmagKey))
                    return;

                // We are checking beforehand since some doors may not have an emagging visual layer.
                if (_sprite.TryGetLayer(entity.Owner, DoorVisualLayers.BaseEmagging, out var _, false))
                    _animationSystem.Play(entity, (Animation)entity.Comp.EmaggingAnimation, DoorComponent.EmagKey);

                return;
        }
    }

    private void UpdateSpriteLayers(Entity<SpriteComponent> sprite, string targetProto)
    {
        if (!ProtoMan.Resolve(targetProto, out var target))
            return;

        if (!target.TryComp(out SpriteComponent? targetSprite, Factory))
            return;

        var old = sprite.Comp.BaseRSI;
        if (old == targetSprite.BaseRSI)
            return;

        _sprite.SetBaseRsi(sprite.AsNullable(), targetSprite.BaseRSI);
        BindAirlockLayers(sprite);
    }
}
