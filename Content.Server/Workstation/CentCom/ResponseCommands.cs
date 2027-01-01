using Content.Server.Administration;
using Content.Server.Workstation.StationGoals;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Workstation.CentCom;

[AdminCommand(AdminFlags.Fun)]
public sealed partial class ResponseCommand : StationGoalCommand
{
    [Dependency] private ResponseSystem _response = default!;

    public override string Command => "wsresponse";
    protected override int StationArgument => 1;

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
    {
        if (args[0] is not ("ert" or "cburn"))
        {
            shell.WriteError(Help);
            return;
        }

        var count = _response.Dispatch(station, args[0] == "cburn");
        if (count == 0)
            shell.WriteError(Loc.GetString("ws-response-no-team"));
        else
            shell.WriteLine(Loc.GetString("ws-response-dispatched", ("count", count)));
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class ResponseTransferCommand : StationGoalCommand
{
    [Dependency] private ResponseSystem _response = default!;

    public override string Command => "wsartifacttransfer";
    protected override int StationArgument => 1;

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
    {
        if (!NetEntity.TryParse(args[0], out var netId)
            || !EntityManager.TryGetEntity(netId, out var shuttle)
            || !_response.Transfer(station, shuttle.Value))
        {
            shell.WriteError(Loc.GetString("ws-response-transfer-failed"));
            return;
        }

        shell.WriteLine(Loc.GetString("ws-response-transferred"));
    }
}
