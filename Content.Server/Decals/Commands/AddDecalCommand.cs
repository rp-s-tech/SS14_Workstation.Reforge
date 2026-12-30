using System.Numerics;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Decals;
using Content.Shared.Maps;
using Robust.Server.GameObjects;
using Robust.Shared.Console;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server.Decals.Commands
{
    [AdminCommand(AdminFlags.Mapping)]
    public sealed partial class AddDecalCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entManager = default!;
        [Dependency] private IPrototypeManager _protoManager = default!;

        public string Command => "adddecal";
        public string Description => Loc.GetString("ws-cmd-adddecal-desc");
        public string Help => Loc.GetString("ws-cmd-adddecal-help", ("command", Command));
        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length < 4 || args.Length > 7)
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-args", ("count", args.Length), ("help", Help)));
                return;
            }

            if (!_protoManager.HasIndex<DecalPrototype>(args[0]))
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-prototype", ("id", args[0])));
            }

            if (!float.TryParse(args[1], out var x))
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-x", ("value", args[1])));
                return;
            }

            if (!float.TryParse(args[2], out var y))
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-y", ("value", args[2])));
                return;
            }

            if (!NetEntity.TryParse(args[3], out var gridIdNet) ||
                !_entManager.TryGetEntity(gridIdNet, out var gridIdRaw) ||
                !_entManager.TryGetComponent(gridIdRaw, out MapGridComponent? grid))
            {
                shell.WriteError(Loc.GetString("ws-cmd-decal-grid-id", ("grid", args[3])));
                return;
            }

            var mapSystem = _entManager.System<MapSystem>();
            var turfSystem = _entManager.System<TurfSystem>();
            var coordinates = new EntityCoordinates(gridIdRaw.Value, new Vector2(x, y));
            if (turfSystem.IsSpace(mapSystem.GetTileRef(gridIdRaw.Value, grid, coordinates)))
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-space", ("coordinates", coordinates.ToString())));
                return;
            }

            Color? color = null;
            var zIndex = 0;
            Angle? rotation = null;
            if (args.Length > 4)
            {
                for (int i = 4; i < args.Length; i++)
                {
                    var rawValue = args[i].Split('=');
                    if (rawValue.Length != 2)
                    {
                        shell.WriteError(Loc.GetString("ws-cmd-adddecal-parameter", ("value", args[i])));
                        return;
                    }

                    switch (rawValue[0])
                    {
                        case "angle":
                            if (!double.TryParse(rawValue[1], out var degrees))
                            {
                                shell.WriteError(Loc.GetString("ws-cmd-adddecal-angle", ("value", rawValue[1])));
                                return;
                            }
                            rotation = Angle.FromDegrees(degrees);
                            break;
                        case "zIndex":
                            if (!int.TryParse(rawValue[1], out zIndex))
                            {
                                shell.WriteError(Loc.GetString("ws-cmd-adddecal-zindex", ("value", rawValue[1])));
                                return;
                            }
                            break;
                        case "color":
                            if (!Color.TryFromName(rawValue[1], out var colorRaw))
                            {
                                shell.WriteError(Loc.GetString("ws-cmd-adddecal-color", ("value", rawValue[1])));
                                return;
                            }

                            color = colorRaw;
                            break;
                        default:
                            shell.WriteError(Loc.GetString("ws-cmd-adddecal-unknown-key", ("key", rawValue[0])));
                            return;
                    }
                }
            }

            if (_entManager.System<DecalSystem>().TryAddDecal(args[0], coordinates, out var uid, color, rotation, zIndex))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-adddecal-success", ("index", uid.ToString())));
            }
            else
            {
                shell.WriteError(Loc.GetString("ws-cmd-adddecal-failure"));
            }
        }
    }
}
