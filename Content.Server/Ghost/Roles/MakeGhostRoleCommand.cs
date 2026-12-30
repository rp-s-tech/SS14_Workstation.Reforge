using Content.Server.Administration;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Administration;
using Content.Shared.Mind.Components;
using Robust.Shared.Console;

namespace Content.Server.Ghost.Roles
{
    [AdminCommand(AdminFlags.Admin)]
    public sealed partial class MakeGhostRoleCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entManager = default!;

        public string Command => "makeghostrole";
        public string Description => Loc.GetString("ws-roles-ghost-make-desc");
        public string Help => Loc.GetString("ws-roles-ghost-make-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length < 3 || args.Length > 4)
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-invalid-args", ("help", Help)));
                return;
            }

            if (!NetEntity.TryParse(args[0], out var uidNet) || !_entManager.TryGetEntity(uidNet, out var uid))
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-invalid-uid", ("uid", args[0])));
                return;
            }

            if (!_entManager.TryGetComponent(uid, out MetaDataComponent? metaData))
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-entity-not-found", ("uid", uid.Value.ToString())));
                return;
            }

            if (_entManager.TryGetComponent(uid, out MindContainerComponent? mind) &&
                mind.HasMind)
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-has-mind",
                    ("name", metaData.EntityName), ("uid", uid.Value.ToString())));
                return;
            }

            var name = args[1];
            var description = args[2];
            var rules = args.Length >= 4 ? args[3] : "ghost-role-component-default-rules";

            if (_entManager.TryGetComponent(uid, out GhostRoleComponent? ghostRole))
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-has-component",
                    ("name", metaData.EntityName),
                    ("uid", uid.Value.ToString()),
                    ("component", nameof(GhostRoleComponent))));
                return;
            }

            if (_entManager.HasComponent<GhostTakeoverAvailableComponent>(uid))
            {
                shell.WriteLine(Loc.GetString("ws-roles-ghost-has-component",
                    ("name", metaData.EntityName),
                    ("uid", uid.Value.ToString()),
                    ("component", nameof(GhostTakeoverAvailableComponent))));
                return;
            }

            ghostRole = _entManager.AddComponent<GhostRoleComponent>(uid.Value);
            _entManager.AddComponent<GhostTakeoverAvailableComponent>(uid.Value);
            ghostRole.RoleName = name;
            ghostRole.RoleDescription = description;
            ghostRole.RoleRules = rules;

            shell.WriteLine(Loc.GetString("ws-roles-ghost-created", ("name", metaData.EntityName)));
        }
    }
}
