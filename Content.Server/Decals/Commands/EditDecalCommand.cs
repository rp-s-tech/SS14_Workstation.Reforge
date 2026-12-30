using System.Numerics;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Decals;
using Robust.Shared.Console;
using Robust.Shared.Map.Components;

namespace Content.Server.Decals;

[AdminCommand(AdminFlags.Mapping)]
public sealed partial class EditDecalCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entManager = default!;

    public string Command => "editdecal";
    public string Description => Loc.GetString("ws-cmd-editdecal-desc");
    public string Help => Loc.GetString("ws-cmd-editdecal-help", ("command", Command));

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 6)
        {
            shell.WriteError(Loc.GetString("ws-cmd-editdecal-min-args"));
            return;
        }

        if (!NetEntity.TryParse(args[0], out var gridIdNet) || !_entManager.TryGetEntity(gridIdNet, out var gridId))
        {
            shell.WriteError(Loc.GetString("ws-cmd-decal-grid-id", ("grid", args[0])));
            return;
        }

        if (!int.TryParse(args[1], out var chunkX) ||
            !int.TryParse(args[2], out var chunkY) ||
            !ushort.TryParse(args[3], out var uid))
        {
            shell.WriteError(Loc.GetString("ws-cmd-decal-invalid-index"));
            return;
        }

        var index = new DecalIndex(new Vector2i(chunkX, chunkY), uid);

        if (!_entManager.HasComponent<MapGridComponent>(gridId))
        {
            shell.WriteError(Loc.GetString("ws-cmd-grid-not-found", ("grid", gridId.Value.ToString())));
            return;
        }

        var decalSystem = _entManager.System<DecalSystem>();
        switch (args[4].ToLower())
        {
            case "position":
                if(args.Length != 7)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 7)));
                    return;
                }

                if (!float.TryParse(args[5], out var x) || !float.TryParse(args[6], out var y))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-parse-position"));
                    return;
                }

                if (!decalSystem.SetDecalPosition(gridId.Value, index, new(gridId.Value, new Vector2(x, y))))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-position"));
                }
                break;
            case "color":
                if(args.Length != 6)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 6)));
                    return;
                }

                if (!Color.TryFromName(args[5], out var color))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-parse-color"));
                    return;
                }

                if (!decalSystem.SetDecalColor(gridId.Value, index, color))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-color"));
                }
                break;
            case "id":
                if(args.Length != 6)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 6)));
                    return;
                }

                if (!decalSystem.SetDecalId(gridId.Value, index, args[5]))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-id"));
                }
                break;
            case "rotation":
                if(args.Length != 6)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 6)));
                    return;
                }

                if (!double.TryParse(args[5], out var degrees))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-parse-rotation"));
                    return;
                }

                if (!decalSystem.SetDecalRotation(gridId.Value, index, Angle.FromDegrees(degrees)))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-rotation"));
                }
                break;
            case "zindex":
                if(args.Length != 6)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 6)));
                    return;
                }

                if (!int.TryParse(args[5], out var zIndex))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-parse-zindex"));
                    return;
                }

                if (!decalSystem.SetDecalZIndex(gridId.Value, index, zIndex))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-zindex"));
                }
                break;
            case "clean":
                if(args.Length != 6)
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-args", ("count", 6)));
                    return;
                }

                if (!bool.TryParse(args[5], out var cleanable))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-parse-cleanable"));
                    return;
                }

                if (!decalSystem.SetDecalCleanable(gridId.Value, index, cleanable))
                {
                    shell.WriteError(Loc.GetString("ws-cmd-editdecal-set-cleanable"));
                }
                break;
            default:
                shell.WriteError(Loc.GetString("ws-cmd-editdecal-mode"));
                return;
        }
    }
}
