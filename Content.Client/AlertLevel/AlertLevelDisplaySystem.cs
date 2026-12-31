using System.Linq;
using Content.Shared.AlertLevel;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Client.AlertLevel;

public sealed partial class AlertLevelDisplaySystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;

    [SubscribeLocalEvent]
    private void OnAppearanceChange(EntityUid uid, AlertLevelDisplayComponent alertLevelDisplay, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        var layer = _sprite.LayerMapReserve((uid, args.Sprite), AlertLevelDisplay.Layer);

        if (args.TryGetData<bool>(AlertLevelDisplay.Powered, out var powered))
            _sprite.LayerSetVisible((uid, args.Sprite), layer, powered);

        if (!args.TryGetData<ProtoId<AlertLevelPrototype>>(AlertLevelDisplay.CurrentLevel, out var level))
        {
            _sprite.LayerSetRsiState((uid, args.Sprite), layer, alertLevelDisplay.AlertVisuals.Values.First());
            return;
        }

        var state = alertLevelDisplay.AlertVisuals.GetValueOrDefault(level);
        // The optional fire alarm art has distinct indicators for levels that share a fallback.
        // Keep explicit prototype mappings and the stock RSI working independently of the override.
        var indicator = (level.Id, state) switch
        {
            ("Yellow", "fire_1") => "fire_4",
            ("Violet", "fire_1") => "fire_5",
            ("Gamma", null) => "fire_6",
            _ => null,
        };
        if (indicator != null
            && _sprite.LayerMapTryGet((uid, args.Sprite), "fireAlarmState", out _, false)
            && _sprite.LayerGetEffectiveRsi((uid, args.Sprite), layer)?.TryGetState(indicator, out _) == true)
            state = indicator;

        _sprite.LayerSetRsiState((uid, args.Sprite), layer, state ?? alertLevelDisplay.AlertVisuals.Values.First());
    }
}
