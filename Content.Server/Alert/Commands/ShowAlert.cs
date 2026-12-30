using Content.Server.Administration;
using Content.Server.Commands;
using Content.Shared.Administration;
using Content.Shared.Alert;
using Robust.Shared.Console;

namespace Content.Server.Alert.Commands
{
    [AdminCommand(AdminFlags.Debug)]
    public sealed partial class ShowAlert : IConsoleCommand
    {
        [Dependency] private IEntityManager _e = default!;

        public string Command => "showalert";
        public string Description => Loc.GetString("ws-cmd-showalert-desc");
        public string Help => Loc.GetString("ws-cmd-showalert-help");

        public void Execute(IConsoleShell shell, string argStr, string[] args)
        {
            var player = shell.Player;
            if (player?.AttachedEntity == null)
            {
                shell.WriteLine(Loc.GetString("ws-cmd-showalert-no-entity"));
                return;
            }

            var attachedEntity = player.AttachedEntity.Value;

            if (args.Length > 2)
            {
                var target = args[2];
                if (!CommandUtils.TryGetAttachedEntityByUsernameOrId(shell, target, player, out attachedEntity)) return;
            }

            if (!_e.TryGetComponent(attachedEntity, out AlertsComponent? alertsComponent))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-alert-no-component"));
                return;
            }

            var alertType = args[0];
            var severity = args[1];
            var alertsSystem = _e.System<AlertsSystem>();
            if (!alertsSystem.TryGet(alertType, out var alert))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-alert-invalid-type", ("type", alertType)));
                return;
            }
            if (!short.TryParse(severity, out var sevint))
            {
                shell.WriteLine(Loc.GetString("ws-cmd-alert-invalid-severity", ("severity", sevint)));
                return;
            }

            short? severity1 = sevint == -1 ? null : sevint;
            alertsSystem.ShowAlert(attachedEntity, alert.ID, severity1, null);
        }
    }
}
