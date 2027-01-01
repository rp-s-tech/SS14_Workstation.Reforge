using System.Globalization;
using System.Linq;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Shared.Administration;
using Content.Shared.Database;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server.Workstation.Bank;

[AdminCommand(AdminFlags.Fun)]
public sealed partial class CrewBonusCommand : LocalizedEntityCommands
{
    [Dependency] private IAdminManager _admins = default!;
    [Dependency] private IAdminLogManager _logs = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private CrewBankSystem _bank = default!;

    public override string Command => "wsbonus";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var admin = shell.Player;
        if (admin != null && !_admins.HasAdminFlag(admin, AdminFlags.Fun))
        {
            shell.WriteError(Loc.GetString("cmd-wsbonus-denied"));
            return;
        }

        if (args.Length < 4 ||
            !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ||
            amount <= 0)
        {
            shell.WriteError(Help);
            return;
        }

        var requestId = args[2];
        var reason = string.Join(" ", args, 3, args.Length - 3).Trim();
        if (requestId.Length is < 1 or > 64 ||
            requestId.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.')) ||
            reason.Length is < 1 or > 256 || reason.Any(char.IsControl))
        {
            shell.WriteError(Help);
            return;
        }

        // A borrowed card must never redirect a personal award to its owner.
        if (!_players.TryGetSessionByUsername(args[0], out var player) ||
            player.AttachedEntity is not { } entity ||
            !_bank.TryGetAccount(entity, out var account) ||
            account.Owner != player.UserId)
        {
            shell.WriteError(Loc.GetString("cmd-wsbonus-no-account"));
            return;
        }

        var paid = _bank.Ledger.TryBonus(account, amount, requestId);
        var issuer = admin == null ? "server console" : $"{admin.Name} ({admin.UserId})";
        var outcome = paid ? "credited" : "rejected";
        _logs.Add(LogType.AdminCommands, LogImpact.High,
            $"{issuer} requested crew bonus {requestId} for {player} (slot {account.Slot}), amount {amount}, result {outcome}, reason {reason}");

        if (!paid)
        {
            shell.WriteError(Loc.GetString("cmd-wsbonus-rejected", ("id", requestId)));
            return;
        }

        shell.WriteLine(Loc.GetString("cmd-wsbonus-paid",
            ("player", player.Name), ("amount", amount), ("id", requestId)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHintOptions(_players.Sessions.Select(player => player.Name),
                Loc.GetString("cmd-wsbonus-player"))
            : CompletionResult.Empty;
    }
}
