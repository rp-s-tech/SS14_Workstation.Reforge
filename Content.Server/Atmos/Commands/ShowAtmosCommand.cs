using Content.Server.Administration;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Atmos.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class ShowAtmos : IConsoleCommand
    {
        [Dependency] private IEntityManager _e = default!;

        public string Command => "showatmos";
        public string Description => Loc.GetString("ws-cmd-showatmos-desc");
        public string Help => Loc.GetString("ws-cmd-showatmos-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            var player = shell.Player;
            if (player == null)
            {
                shell.WriteLine(Loc.GetString("shell-only-players-can-run-this-command"));
                return;
            }

            var atmosDebug = _e.System<AtmosDebugOverlaySystem>();
            var enabled = atmosDebug.ToggleObserver(player);

            shell.WriteLine(enabled
                ? Loc.GetString("ws-cmd-showatmos-enabled")
                : Loc.GetString("ws-cmd-showatmos-disabled"));
        }
    }
}
