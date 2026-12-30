using Content.Server.Administration;
using Content.Server.Fluids.EntitySystems;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Fluids;

[AdminCommand(AdminFlags.Debug)]
public sealed partial class ShowFluidsCommand : IConsoleCommand
{
    [Dependency] private IEntitySystemManager _entitySystem = default!;
    public string Command => "showfluids";
    public string Description => Loc.GetString("ws-fluids-showfluids-desc");
    public string Help => Loc.GetString("ws-fluids-showfluids-help", ("command", Command));
    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var player = shell.Player;
        if (player == null)
        {
            shell.WriteLine(Loc.GetString("ws-fluids-showfluids-player"));
            return;
        }

        var fluidDebug = _entitySystem.GetEntitySystem<PuddleDebugDebugOverlaySystem>();
        var enabled = fluidDebug.ToggleObserver(player);

        shell.WriteLine(enabled
            ? Loc.GetString("ws-fluids-showfluids-enabled")
            : Loc.GetString("ws-fluids-showfluids-disabled"));
    }
}
