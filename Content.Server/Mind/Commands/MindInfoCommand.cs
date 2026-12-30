using System.Text;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Mind;
using Content.Shared.Roles;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server.Mind.Commands
{
    [AdminCommand(AdminFlags.Admin)]
    public sealed partial class MindInfoCommand : LocalizedEntityCommands
    {
        [Dependency] private IPlayerManager _playerManager = default!;
        [Dependency] private SharedRoleSystem _roles = default!;
        [Dependency] private SharedMindSystem _minds = default!;

        public override string Command => "mindinfo";

        public override void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length != 1)
            {
                shell.WriteLine(Loc.GetString($"shell-need-exactly-one-argument"));
                return;
            }

            if (!_playerManager.TryGetSessionByUsername(args[0], out var session))
            {
                shell.WriteLine(Loc.GetString($"cmd-mindinfo-mind-not-found"));
                return;
            }

            if (!_minds.TryGetMind(session, out var mindId, out var mind))
            {
                shell.WriteLine(Loc.GetString($"cmd-mindinfo-mind-not-found"));
                return;
            }

            var builder = new StringBuilder();
            builder.Append(Loc.GetString("ws-cmd-mindinfo-header",
                ("player", mind.UserId?.ToString() ?? string.Empty),
                ("mob", mind.OwnedEntity?.ToString() ?? string.Empty))).Append(' ');

            foreach (var role in _roles.MindGetAllRoleInfo(mindId))
            {
                builder.Append(Loc.TryGetString(role.Name, out var name) ? name : role.Name).Append(' ');
            }

            shell.WriteLine(builder.ToString());
        }
    }
}
