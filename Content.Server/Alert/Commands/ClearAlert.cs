using Content.Server.Administration;
using Content.Server.Commands;
using Content.Shared.Administration;
using Content.Shared.Alert;
using Robust.Shared.Console;

namespace Content.Server.Alert.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class ClearAlert : IConsoleCommand
    {
        [Dependency] private IEntityManager _e = default!;

        public string Command => "clearalert";
        public string Description => Loc.GetString("ws-cmd-clearalert-desc");
        public string Help => Loc.GetString("ws-cmd-clearalert-help");

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            var player = shell.Player;
            if (player?.AttachedEntity == null)
            {
                shell.WriteLine(Loc.GetString("ws-cmd-clearalert-no-entity"));
                return;
            }

            var attachedEntity = player.AttachedEntity.Value;

            if (args.Length > 1)
            {
                var target = args[1];
                if (!CommandUtils.TryGetAttachedEntityByUsernameOrId(shell, target, player, out attachedEntity)) return;
            }

            if (!_e.TryGetComponent(attachedEntity, out AlertsComponent? alertsComponent))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-alert-no-component"));
                return;
            }

            var alertType = args[0];
            var alertsSystem = _e.System<AlertsSystem>();
            if (!alertsSystem.TryGet(alertType, out var alert))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-alert-invalid-type", ("type", alertType)));
                return;
            }

            alertsSystem.ClearAlert(attachedEntity, alert.ID);
        }
    }
}
