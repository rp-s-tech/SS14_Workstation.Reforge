using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server.Construction.Commands;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class TileReplaceCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entManager = default!;
    [Dependency] private ITileDefinitionManager _tileDef = default!;

    // ReSharper disable once StringLiteralTypo
    public string Command => "tilereplace";
    public string Description => Loc.GetString("ws-cmd-tilereplace-desc");
    public string Help => Loc.GetString("ws-cmd-tilereplace-help", ("command", Command));

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var player = shell.Player;
        EntityUid? gridId;
        string tileIdA;
        string tileIdB;

        switch (args.Length)
        {
            case 2:
                if (player?.AttachedEntity is not { Valid: true } playerEntity)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-grid-player-only"));
                    return;
                }

                gridId = _entManager.GetComponent<TransformComponent>(playerEntity).GridUid;
                tileIdA = args[0];
                tileIdB = args[1];
                break;
            case 3:
                if (!NetEntity.TryParse(args[0], out var idNet) ||
                    !_entManager.TryGetEntity(idNet, out var id))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-grid-invalid-entity", ("id", args[0])));
                    return;
                }

                gridId = id;
                tileIdA = args[1];
                tileIdB = args[2];
                break;
            default:
                shell.WriteLine(Help);
                return;
        }

        var tileA = _tileDef[tileIdA];
        var tileB = _tileDef[tileIdB];

        if (!_entManager.TryGetComponent(gridId, out MapGridComponent? grid))
        {
            shell.WriteError(gridId is { } gridUid
                ? Loc.GetString("ws-cmd-grid-not-found", ("grid", gridUid.ToString()))
                : Loc.GetString("ws-cmd-grid-missing"));
            return;
        }

        if (!_entManager.EntityExists(gridId))
        {
            shell.WriteError(Loc.GetString("ws-cmd-grid-no-entity", ("grid", gridId.Value.ToString())));
            return;
        }

        var mapSystem = _entManager.System<SharedMapSystem>();

        var changed = 0;
        foreach (var tile in mapSystem.GetAllTiles(gridId.Value, grid))
        {
            var tileContent = tile.Tile;
            if (tileContent.TypeId == tileA.TileId)
            {
                mapSystem.SetTile(gridId.Value, grid, tile.GridIndices, new Tile(tileB.TileId));
                changed++;
            }
        }

        shell.WriteLine(Loc.GetString("ws-cmd-tiles-result", ("count", changed)));
    }
}

