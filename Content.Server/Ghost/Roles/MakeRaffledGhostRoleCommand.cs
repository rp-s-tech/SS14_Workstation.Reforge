using System.Linq;
using Content.Server.Administration;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Ghost.Roles.Raffles;
using Content.Shared.Administration;
using Content.Shared.Ghost.Roles.Raffles;
using Content.Shared.Mind.Components;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server.Ghost.Roles
{
    [AdminCommand(AdminFlags.Admin)]
    public sealed partial class MakeRaffledGhostRoleCommand : IConsoleCommand
    {
        [Dependency] private IPrototypeManager _protoManager = default!;
        [Dependency] private IEntityManager _entManager = default!;

        public string Command => "makeghostroleraffled";
        public string Description => Loc.GetString("ws-roles-ghost-raffle-desc");
        public string Help => Loc.GetString("ws-roles-ghost-raffle-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            if (args.Length is < 4 or > 7)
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

            var name = args[1];
            var description = args[2];

            // if the rules are specified then use those, otherwise use the default
            var rules = args.Length switch
            {
                5 => args[4],
                7 => args[6],
                _ => "ghost-role-component-default-rules",
            };

            // is it an invocation with a prototype ID and optional rules?
            var isProto = args.Length is 4 or 5;
            GhostRoleRaffleSettings settings;

            if (isProto)
            {
                if (!_protoManager.TryIndex<GhostRoleRaffleSettingsPrototype>(args[3], out var proto))
                {
                    var validProtos = string.Join(", ",
                        _protoManager.EnumeratePrototypes<GhostRoleRaffleSettingsPrototype>().Select(p => p.ID)
                    );

                    shell.WriteLine(Loc.GetString("ws-roles-ghost-raffle-invalid-settings",
                        ("settings", args[3]), ("options", validProtos)));
                    return;
                }

                settings = proto.Settings;
            }
            else
            {
                if (!uint.TryParse(args[3], out var initial)
                    || !uint.TryParse(args[4], out var extends)
                    || !uint.TryParse(args[5], out var max)
                    || initial == 0 || max == 0)
                {
                    shell.WriteLine(Loc.GetString("ws-roles-ghost-raffle-invalid-duration"));
                    return;
                }

                if (initial > max)
                {
                    shell.WriteLine(Loc.GetString("ws-roles-ghost-raffle-initial-too-long"));
                    return;
                }

                settings = new GhostRoleRaffleSettings()
                {
                    InitialDuration = initial,
                    JoinExtendsDurationBy = extends,
                    MaxDuration = max
                };
            }

            ghostRole = _entManager.AddComponent<GhostRoleComponent>(uid.Value);
            _entManager.AddComponent<GhostTakeoverAvailableComponent>(uid.Value);
            ghostRole.RoleName = name;
            ghostRole.RoleDescription = description;
            ghostRole.RoleRules = rules;
            ghostRole.RaffleConfig = new GhostRoleRaffleConfig(settings);

            shell.WriteLine(Loc.GetString("ws-roles-ghost-raffle-created", ("name", metaData.EntityName)));
        }
    }
}
