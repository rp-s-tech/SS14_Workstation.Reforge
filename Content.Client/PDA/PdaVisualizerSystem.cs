using Content.Shared.Light;
using Content.Shared.PDA;
using Robust.Client.GameObjects;

namespace Content.Client.PDA;

public sealed partial class PdaVisualizerSystem : VisualizerSystem<PdaVisualsComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, PdaVisualsComponent comp, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (args.TryGetData<string>(PdaVisuals.PdaType, out var pdaType))
        {
            SpriteSystem.LayerSetRsiState((uid, args.Sprite), PdaVisualLayers.Base, pdaType);
            UpdateOverlayLayout(uid, args.Sprite, pdaType);
        }

        if (args.TryGetData<bool>(UnpoweredFlashlightVisuals.LightOn, out var isFlashlightOn))
            SpriteSystem.LayerSetVisible((uid, args.Sprite), PdaVisualLayers.Flashlight, isFlashlightOn);

        if (args.TryGetData<bool>(PdaVisuals.IdCardInserted, out var isCardInserted))
            SpriteSystem.LayerSetVisible((uid, args.Sprite), PdaVisualLayers.IdLight, isCardInserted);
    }

    // The alternate cases move both the card slot and the flashlight. Leave new upstream
    // cases, the tram driver's PDA and prototypes with custom or wide overlays alone.
    private void UpdateOverlayLayout(EntityUid uid, SpriteComponent sprite, string pdaType)
    {
        if (sprite.BaseRSI is not { } rsi ||
            !rsi.TryGetState("ws-light_overlay", out _) ||
            !rsi.TryGetState("ws-id_overlay", out _) ||
            !SpriteSystem.LayerMapTryGet((uid, sprite), PdaVisualLayers.Flashlight, out var light, false) ||
            !SpriteSystem.LayerMapTryGet((uid, sprite), PdaVisualLayers.IdLight, out var card, false) ||
            SpriteSystem.LayerGetRsiState((uid, sprite), light).Name is not ("light_overlay" or "ws-light_overlay") ||
            SpriteSystem.LayerGetRsiState((uid, sprite), card).Name is not ("id_overlay" or "ws-id_overlay"))
            return;

        var alternate = HasAlternateLayout(pdaType) && rsi.TryGetState(pdaType, out var body) && body.DelayCount == 4;
        SpriteSystem.LayerSetRsiState((uid, sprite), light, alternate ? "ws-light_overlay" : "light_overlay");
        SpriteSystem.LayerSetRsiState((uid, sprite), card, alternate ? "ws-id_overlay" : "id_overlay");
    }

    private static bool HasAlternateLayout(string state) => state is
        "pda" or "pda-atmos" or "pda-bartender" or "pda-boxer" or "pda-brigmedic" or "pda-captain" or
        "pda-cargo" or "pda-ce" or "pda-centcom" or "pda-chaplain" or "pda-chemistry" or "pda-clear" or
        "pda-clown" or "pda-cluwne" or "pda-cmo" or "pda-cook" or "pda-detective" or "pda-engineer" or
        "pda-ert" or "pda-hop" or "pda-hos" or "pda-hydro" or "pda-interncadet" or "pda-internmed" or
        "pda-internsci" or "pda-internservice" or "pda-interntech" or "pda-janitor" or "pda-lawyer" or
        "pda-medical" or "pda-mime" or "pda-miner" or "pda-musician" or "pda-ninja" or "pda-paramedic" or
        "pda-pirate" or "pda-qm" or "pda-rd" or "pda-reporter" or "pda-science" or "pda-security" or
        "pda-seniorcourier" or "pda-seniorengineer" or "pda-seniorofficer" or "pda-seniorphysician" or
        "pda-seniorresearcher" or "pda-syndi" or "pda-syndi-commander" or "pda-syndi-corpsman" or
        "pda-syndi-operative" or "pda-warden" or "pda-zookeeper";

    public enum PdaVisualLayers : byte
    {
        Base,
        Flashlight,
        IdLight
    }
}
