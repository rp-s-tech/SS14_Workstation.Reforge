using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.Economy;

/// <summary>Credits per payroll cycle, keyed by the original job prototype ID.</summary>
[Prototype]
public sealed partial class WorkstationSalariesPrototype : IPrototype
{
    public static readonly ProtoId<WorkstationSalariesPrototype> Standard = "WorkstationStandardSalaries";

    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public Dictionary<ProtoId<JobPrototype>, int> Rates = [];

    /// <summary>Missing or invalid rates must never result in a debit.</summary>
    public int GetRate(string? jobId)
    {
        return jobId != null && Rates.TryGetValue(jobId, out var rate) && rate > 0 ? rate : 0;
    }
}
