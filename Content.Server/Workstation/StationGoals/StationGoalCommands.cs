using System.Linq;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.Station.Systems;
using Robust.Shared.Console;

namespace Content.Server.Workstation.StationGoals;

public abstract partial class StationGoalCommand : LocalizedEntityCommands
{
    [Dependency] protected StationGoalSystem Goals = default!;
    [Dependency] private StationSystem _stations = default!;

    protected virtual int StationArgument => 0;
    protected virtual bool AllowMultipleStations => false;

    private IEnumerable<EntityUid> Stations()
        => _stations.GetStationsSet().Where(Goals.IsEligibleStation);

    private string Name(EntityUid station)
        => EntityManager.GetComponent<MetaDataComponent>(station).EntityName;

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length != StationArgument + 1)
            return CompletionResult.Empty;

        return CompletionResult.FromHintOptions(
            Stations().Select(uid => new CompletionOption(EntityManager.GetNetEntity(uid).ToString(), Name(uid))),
            Loc.GetString("ws-station-goal-command-station"));
    }

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length == StationArgument + 1)
        {
            if (!NetEntity.TryParse(args[StationArgument], out var netId)
                || !EntityManager.TryGetEntity(netId, out var uid)
                || !Goals.IsEligibleStation(uid.Value))
            {
                shell.WriteError(Loc.GetString("ws-station-goal-command-invalid-station"));
                return;
            }

            ExecuteStation(shell, uid.Value, args);
            return;
        }

        if (args.Length != StationArgument)
        {
            shell.WriteError(Help);
            return;
        }

        var stations = Stations().ToArray();
        if (stations.Length == 0)
        {
            shell.WriteError(Loc.GetString("ws-station-goal-command-no-stations"));
            return;
        }

        if (stations.Length > 1 && !AllowMultipleStations)
        {
            shell.WriteError(Loc.GetString("ws-station-goal-command-ambiguous"));
            return;
        }

        foreach (var station in stations)
            ExecuteStation(shell, station, args);
    }

    protected abstract void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args);

    protected void ShowStatus(IConsoleShell shell, EntityUid station)
    {
        var name = $"{Name(station)} ({EntityManager.GetNetEntity(station)})";
        if (!Goals.TryGetGoal(station, out var id, out var status, out var sent) || id == null)
        {
            shell.WriteLine(Loc.GetString("ws-station-goal-command-inactive", ("station", name)));
            return;
        }

        if (!sent)
        {
            shell.WriteLine(Loc.GetString("ws-station-goal-command-pending", ("station", name), ("goal", id)));
            return;
        }

        shell.WriteLine(Loc.GetString("ws-station-goal-command-status",
            ("station", name),
            ("goal", id),
            ("recipients", status.Recipients),
            ("queued", status.Queued),
            ("printed", status.Printed),
            ("missing", status.Missing)));
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class StationGoalStatusCommand : StationGoalCommand
{
    public override string Command => "stationgoal";
    protected override bool AllowMultipleStations => true;

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
        => ShowStatus(shell, station);
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class SendStationGoalCommand : StationGoalCommand
{
    public override string Command => "sendstationgoal";
    protected override int StationArgument => 1;

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
        => args.Length == 1
            ? CompletionResult.FromHintOptions(CompletionHelper.PrototypeIDs<StationGoalPrototype>(),
                Loc.GetString("ws-station-goal-command-goal"))
            : base.GetCompletion(shell, args);

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
    {
        if (!Goals.SendGoal(station, args[0]))
        {
            shell.WriteError(Loc.GetString("ws-station-goal-command-invalid-goal", ("goal", args[0])));
            return;
        }

        ShowStatus(shell, station);
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class DisableStationGoalCommand : StationGoalCommand
{
    public override string Command => "disablestationgoal";

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
    {
        if (!Goals.DisableGoal(station))
        {
            shell.WriteError(Loc.GetString("ws-station-goal-command-invalid-station"));
            return;
        }

        ShowStatus(shell, station);
    }
}

[AdminCommand(AdminFlags.Fun)]
public sealed partial class ReprintStationGoalCommand : StationGoalCommand
{
    public override string Command => "reprintstationgoal";

    protected override void ExecuteStation(IConsoleShell shell, EntityUid station, string[] args)
    {
        if (!Goals.ReprintGoal(station))
        {
            shell.WriteError(Loc.GetString("ws-station-goal-command-cannot-reprint"));
            return;
        }

        ShowStatus(shell, station);
    }
}
