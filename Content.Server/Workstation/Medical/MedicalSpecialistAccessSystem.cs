using Content.Server.Access.Components;
using Content.Server.Workstation.Jobs;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Medical;

/// <summary>Recheck the current job and worn card both when starting and completing a procedure.</summary>
public sealed partial class MedicalSpecialistAccessSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedIdCardSystem _cards = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private AccessReaderSystem _readers = default!;

    public bool CanDiagnose(EntityUid actor) => HasPermission(actor, Procedure.Diagnosis);

    public bool CanOperate(EntityUid actor) => HasPermission(actor, Procedure.Surgery);

    public bool CanPerformAutopsy(EntityUid actor) => HasPermission(actor, Procedure.Autopsy);

    private bool HasPermission(EntityUid actor, Procedure procedure)
    {
        if (!_config.GetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled)
            || !_mobs.IsAlive(actor)
            || !_minds.TryGetMind(actor, out var mindId, out var mind)
            || mind.OwnedEntity != actor || mind.IsVisitingEntity
            || !_jobs.MindTryGetJob(mindId, out var job)
            || !_jobs.JobIsInDepartment(job.ID, "Medical")
            || !_inventory.TryGetSlotEntity(actor, "id", out var worn)
            || !_cards.TryGetIdCard(worn.Value, out var card)
            || TerminatingOrDeleted(card.Owner)
            || !MatchesCredential(card, MetaData(actor).EntityName, job))
            return false;

        // Restrict access sources to this card, excluding held items and other credentials.
        var access = _readers.FindAccessTags(actor, [card.Owner]);
        if (!access.Contains("Medical"))
            return false;

        return (procedure, job.ID) switch
        {
            (Procedure.Diagnosis, _) => true,
            (_, "ChiefMedicalOfficer") => access.Contains("ChiefMedicalOfficer"),
            (Procedure.Surgery, "WorkstationSurgeon") => access.Contains("WorkstationSurgery"),
            (Procedure.Autopsy, "WorkstationPathologist") => access.Contains("WorkstationAutopsy"),
            _ => false,
        };
    }

    private bool MatchesCredential(Entity<IdCardComponent> card, string name, JobPrototype job)
    {
        if (string.IsNullOrWhiteSpace(name) || card.Comp.FullName != name)
            return false;

        if (TryComp<StationRecordKeyStorageComponent>(card.Owner, out var storage) && storage.Key is { } key)
            return _records.TryGetRecord<GeneralStationRecord>(key, out var record)
                   && record.Name == name && record.JobPrototype == job.ID;

        // Unlinked cards may be rewritten by the ID console or issued directly from a preset.
        if (card.Comp.JobPrototype is { } assigned)
            return assigned.Id == job.ID;

        return TryComp<PresetIdCardComponent>(card.Owner, out var preset)
               && preset.JobName?.Id == job.ID && card.Comp.LocalizedJobTitle == job.LocalizedName;
    }

    private enum Procedure : byte
    {
        Diagnosis,
        Surgery,
        Autopsy,
    }
}
