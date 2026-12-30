using Content.Server.Administration;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Administration;
using Content.Shared.Atmos;
using Robust.Shared.Console;
using Robust.Shared.Map.Components;

namespace Content.Server.Atmos.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class SetAtmosTemperatureCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entManager = default!;

        public string Command => "setatmostemp";
        public string Description => Loc.GetString("ws-cmd-setatmostemp-desc");
        public string Help => Loc.GetString("ws-cmd-setatmostemp-help");

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length < 2)
                return;

            if (!_entManager.TryParseNetEntity(args[0], out var gridId)
                || !float.TryParse(args[1], out var temperature))
            {
                return;
            }

            if (temperature < Atmospherics.TCMB)
            {
                shell.WriteLine(Loc.GetString("ws-cmd-atmos-invalid-temp"));
                return;
            }

            if (!gridId.Value.IsValid() || !_entManager.HasComponent<MapGridComponent>(gridId))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-atmos-invalid-grid-id"));
                return;
            }

            var atmosphereSystem = _entManager.System<AtmosphereSystem>();

            var tiles = 0;
            foreach (var tile in atmosphereSystem.GetAllMixtures(gridId.Value, true))
            {
                tiles++;
                tile.Temperature = temperature;
            }

            shell.WriteLine(Loc.GetString("ws-cmd-setatmostemp-changed", ("tiles", tiles)));
        }
    }
}
