using Content.Server.Administration;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Administration;
using Content.Shared.Atmos.Components;
using Robust.Shared.Console;
using Robust.Shared.Map.Components;

namespace Content.Server.Atmos.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class AddAtmosCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entities = default!;

        public string Command => "addatmos";
        public string Description => Loc.GetString("ws-cmd-addatmos-desc");
        public string Help => Loc.GetString("ws-cmd-addatmos-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length < 1)
            {
                shell.WriteLine(Help);
                return;
            }

            if (!NetEntity.TryParse(args[0], out var eNet) || !_entities.TryGetEntity(eNet, out var euid))
            {
                shell.WriteError(Loc.GetString("ws-cmd-atmos-parse-euid", ("uid", args[0])));
                return;
            }

            if (!_entities.HasComponent<MapGridComponent>(euid))
            {
                shell.WriteError(Loc.GetString("ws-cmd-atmos-not-grid", ("uid", euid.Value.ToString())));
                return;
            }

            var atmos = _entities.EntitySysManager.GetEntitySystem<AtmosphereSystem>();

            if (atmos.HasAtmosphere(euid.Value))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-addatmos-already"));
                return;
            }

            _entities.AddComponent<GridAtmosphereComponent>(euid.Value);

            shell.WriteLine(Loc.GetString("ws-cmd-addatmos-added", ("uid", euid.Value.ToString())));
        }
    }
}
