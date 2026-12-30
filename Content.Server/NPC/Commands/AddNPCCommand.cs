using Content.Server.Administration;
using Content.Server.NPC.HTN;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.NPC.Commands
{
    [AdminCommand(AdminFlags.Fun)]
    public sealed partial class AddNPCCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entities = default!;

        public string Command => "addnpc";
        public string Description => Loc.GetString("ws-cmd-addnpc-desc");
        public string Help => Loc.GetString("ws-cmd-addnpc-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length != 2)
            {
                shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
                return;
            }

            var nent = new NetEntity(int.Parse(args[0]));

            if (!_entities.TryGetEntity(nent, out var entId))
            {
                shell.WriteError(Loc.GetString("shell-could-not-find-entity-with-uid", ("uid", nent.ToString())));
                return;
            }

            if (_entities.HasComponent<HTNComponent>(entId))
            {
                shell.WriteError(Loc.GetString("ws-cmd-addnpc-exists"));
                return;
            }

            var comp = _entities.AddComponent<HTNComponent>(entId.Value);
            comp.RootTask = new HTNCompoundTask()
            {
                Task = args[1]
            };
            shell.WriteLine(Loc.GetString("ws-cmd-addnpc-success"));
        }
    }
}
