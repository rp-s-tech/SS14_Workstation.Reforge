using System.Linq;
using Content.Shared.Workstation.Jobs;
using Robust.Shared.Serialization;

namespace Content.Shared.Roles;

public sealed partial class DepartmentPrototype : ISerializationHooks
{
    // Keep department membership stable for saved preferences, ID cards and
    // records on both sides, even when automatic station slots are disabled.
    void ISerializationHooks.AfterDeserialization()
    {
        foreach (var role in WorkstationJobs.Roles.Concat(WorkstationJobs.MedicalSpecialists))
        {
            if (role.Department.Id == ID && !Roles.Contains(role.Job))
                Roles.Add(role.Job);
        }
    }
}
