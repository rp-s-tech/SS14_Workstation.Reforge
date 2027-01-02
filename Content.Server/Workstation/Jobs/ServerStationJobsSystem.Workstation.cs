using System.Linq;
using Content.Server.Workstation.Jobs;
using Content.Shared.Buckle.Components;
using Content.Shared.Roles;
using Content.Shared.Spawners.Components;
using Content.Shared.Station.Components;
using Content.Shared.Workstation.Jobs;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server.Station.Systems;

public sealed partial class ServerStationJobsSystem
{
    [Dependency] private ServerStationSystem _workstationStations = default!;

    private void AddWorkstationJobs(EntityUid station)
    {
        var standard = _configurationManager.GetCVar(WorkstationJobCVars.Enabled);
        var medical = _configurationManager.GetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled);
        if ((!standard && !medical)
            || MetaData(station).EntityPrototype?.ID != "StandardNanotrasenStation"
            || !TryComp<StationJobsComponent>(station, out var jobs))
            return;

        // The freshly loaded grids may still be paused. A generic spawn or a
        // matching marker on another station is not a suitable workplace.
        var workplaces = new Dictionary<ProtoId<JobPrototype>, Stack<EntityCoordinates>>();
        var query = AllEntityQuery<SpawnPointComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var point, out var transform))
        {
            if (point.SpawnType == SpawnPointType.Job
                && point.Job is { } job
                && _workstationStations.GetOwningStation(uid, transform) == station)
                workplaces.GetOrNew(job).Push(transform.Coordinates);
        }

        bool HasWorkplace(ProtoId<JobPrototype> job) =>
            jobs.SetupAvailableJobs.TryGetValue(job, out var slots)
            && slots[1] != 0
            && workplaces.ContainsKey(job);

        IEnumerable<WorkstationJob> roles = standard ? WorkstationJobs.Roles : [];
        if (medical && HasWorkplace("MedicalDoctor") && HasOperatingTable(station))
            roles = roles.Concat(WorkstationJobs.MedicalSpecialists);

        foreach (var role in roles)
        {
            // Explicit map settings (including zero slots) always take priority.
            if (jobs.SetupAvailableJobs.ContainsKey(role.Job)
                || jobs.JobList.ContainsKey(role.Job)
                || !HasWorkplace(role.Workplace)
                || role.AdditionalWorkplace is { } other && !HasWorkplace(other))
                continue;

            if (!workplaces.ContainsKey(role.Job))
            {
                // Prefer distinct positions when multiple roles share a workplace.
                var positions = workplaces[role.Workplace];
                var marker = SpawnAttachedTo("SpawnPointWorkstationJob", positions.Count > 1 ? positions.Pop() : positions.Peek());
                var point = Comp<SpawnPointComponent>(marker);
                point.Job = role.Job;
                point.SpawnType = SpawnPointType.Job;
            }

            // Optional at round start, one shared slot for round start and late join.
            jobs.SetupAvailableJobs.Add(role.Job, [0, 1]);
            jobs.MidRoundTotalJobs++;
            TryAdjustJobSlot(station, role.Job.Id, 1, createSlot: true, stationJobs: jobs);
        }
    }

    private bool HasOperatingTable(EntityUid station)
    {
        var tables = AllEntityQuery<StrapComponent, TransformComponent>();
        while (tables.MoveNext(out var uid, out _, out var transform))
        {
            if (transform.Anchored && MetaData(uid).EntityPrototype?.ID == "OperatingTable"
                && _workstationStations.GetOwningStation(uid, transform) == station)
                return true;
        }

        return false;
    }
}
