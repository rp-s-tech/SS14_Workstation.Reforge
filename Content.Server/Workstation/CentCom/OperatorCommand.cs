using System.Linq;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server.Workstation.CentCom;

[AdminCommand(AdminFlags.Admin)]
public sealed partial class OperatorCommand : LocalizedEntityCommands
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private OperatorSystem _operators = default!;

    public override string Command => "wsccoperator";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length is < 1 or > 2)
        {
            shell.WriteError(Help);
            return;
        }

        if (!_players.TryGetSessionByUsername(args[0], out var player))
        {
            shell.WriteError(Loc.GetString("shell-target-player-does-not-exist"));
            return;
        }

        var stations = _operators.GetStations().ToArray();
        if (args.Length == 1 && stations.Length > 1)
        {
            shell.WriteError(Loc.GetString("cmd-wsccoperator-ambiguous"));
            return;
        }

        EntityUid station;
        if (args.Length == 1 && stations.Length == 1)
            station = stations[0];
        else if (args.Length == 2 &&
            NetEntity.TryParse(args[1], out var netId) &&
            EntityManager.TryGetEntity(netId, out var selected) &&
            stations.Contains(selected.Value))
            station = selected.Value;
        else
        {
            shell.WriteError(Loc.GetString("cmd-wsccoperator-invalid-station"));
            return;
        }

        if (_operators.Assign(player, station) is { } error)
        {
            shell.WriteError(Loc.GetString(error));
            return;
        }

        shell.WriteLine(Loc.GetString("cmd-wsccoperator-success", ("player", player.Name)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(players: _players),
                Loc.GetString("cmd-wsccoperator-player")),
            2 => CompletionResult.FromHintOptions(_operators.GetStations().Select(station =>
                new CompletionOption(EntityManager.GetNetEntity(station).ToString(),
                    EntityManager.GetComponent<MetaDataComponent>(station).EntityName)),
                Loc.GetString("cmd-wsccoperator-station")),
            _ => CompletionResult.Empty,
        };
    }
}
