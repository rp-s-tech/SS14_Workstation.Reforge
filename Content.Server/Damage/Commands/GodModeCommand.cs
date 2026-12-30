using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Damage.Systems;
using Robust.Shared.Console;

namespace Content.Server.Damage.Commands
{
    [AdminCommand(AdminFlags.Fun)]
    public sealed partial class GodModeCommand : IConsoleCommand
    {
        [Dependency] private IEntityManager _entManager = default!;

        public string Command => "godmode";
        public string Description => Loc.GetString("ws-cmd-godmode-desc");
        public string Help => Loc.GetString("ws-cmd-godmode-help", ("command", Command));

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            var player = shell.Player;
            EntityUid entity;

            switch (args.Length)
            {
                case 0:
                    if (player == null)
                    {
                        shell.WriteLine(Loc.GetString("ws-cmd-godmode-no-player"));
                        return;
                    }

                    if (player.AttachedEntity == null)
                    {
                        shell.WriteLine(Loc.GetString("ws-cmd-godmode-no-entity"));
                        return;
                    }

                    entity = player.AttachedEntity.Value;
                    break;
                case 1:
                    if (!NetEntity.TryParse(args[0], out var idNet) || !_entManager.TryGetEntity(idNet, out var id))
                    {
                        shell.WriteLine(Loc.GetString("ws-cmd-godmode-invalid-id", ("id", args[0])));
                        return;
                    }

                    if (!_entManager.EntityExists(id))
                    {
                        shell.WriteLine(Loc.GetString("ws-cmd-godmode-not-found", ("id", id.Value.ToString())));
                        return;
                    }

                    entity = id.Value;
                    break;
                default:
                    shell.WriteLine(Help);
                    return;
            }

            var godmodeSystem = _entManager.System<SharedGodmodeSystem>();
            var enabled = godmodeSystem.ToggleGodmode(entity);

            var name = _entManager.GetComponent<MetaDataComponent>(entity).EntityName;

            shell.WriteLine(enabled
                ? Loc.GetString("ws-cmd-godmode-enabled", ("name", name), ("id", entity.ToString()))
                : Loc.GetString("ws-cmd-godmode-disabled", ("name", name), ("id", entity.ToString())));
        }
    }
}
