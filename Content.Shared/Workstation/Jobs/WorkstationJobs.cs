using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared.Workstation.Jobs;

/// <summary>
/// The base job supplies a workplace only. Access, equipment, requirements and
/// records are resolved through the new job's own prototype.
/// </summary>
public readonly record struct WorkstationJob(
    ProtoId<JobPrototype> Job,
    ProtoId<DepartmentPrototype> Department,
    ProtoId<JobPrototype> Workplace,
    ProtoId<JobPrototype>? AdditionalWorkplace = null);

public static class WorkstationJobs
{
    public static readonly IReadOnlyList<WorkstationJob> Roles =
    [
        new("SeniorEngineer", "Engineering", "StationEngineer"),
        new("SeniorPhysician", "Medical", "MedicalDoctor"),
        new("SeniorResearcher", "Science", "Scientist"),
        new("SeniorOfficer", "Security", "SecurityOfficer"),
        new("Brigmedic", "Security", "SecurityOfficer", "MedicalDoctor"),
        new("IAA", "Service", "Lawyer"),
    ];

    public static readonly IReadOnlyList<WorkstationJob> MedicalSpecialists =
    [
        new("WorkstationSurgeon", "Medical", "MedicalDoctor"),
        new("WorkstationPathologist", "Medical", "MedicalDoctor"),
    ];
}
