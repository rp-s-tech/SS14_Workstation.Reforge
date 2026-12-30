using Content.Server.Administration;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Atmos.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class ListGasesCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _e = default!;

        public string Command => "listgases";
        public string Description => Loc.GetString("ws-cmd-listgases-desc");
        public string Help => Command;

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            var atmosSystem = _e.System<AtmosphereSystem>();

            foreach (var gasPrototype in atmosSystem.Gases)
            {
                var gasName = Loc.GetString(gasPrototype.Name);
                shell.WriteLine(Loc.GetString("ws-cmd-listgases-entry", ("name", gasName), ("id", gasPrototype.ID)));
            }
        }
    }

}
