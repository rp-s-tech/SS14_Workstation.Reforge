using Content.Server.Maps;
using Content.Server.Workstation.Jobs;
using Content.Shared.Buckle.Components;

namespace Content.Server.Workstation.Surgery;

public sealed partial class SurgerySystem
{
    [Dependency] private MetaDataSystem _metadata = default!;

    private string? TableDescription()
    {
        if (!_config.GetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled))
            return null;

        return _config.GetCVar(SurgeryCVars.Enabled)
            ? Loc.GetString("workstation-surgery-table-description")
            : Loc.GetString("workstation-autopsy-table-description");
    }

    private void OnTableMapInit(Entity<StrapComponent> ent, ref MapInitEvent args)
    {
        var meta = MetaData(ent);
        if (meta.EntityPrototype?.ID == "OperatingTable" && TableDescription() is { } description)
            UpdateTableDescription(ent, meta, description);
    }

    private void OnSettingsChanged(bool enabled)
    {
        _operations.Clear();
        var description = TableDescription();
        var tables = AllEntityQuery<StrapComponent, MetaDataComponent>();
        while (tables.MoveNext(out var uid, out _, out var meta))
        {
            if (meta.EntityPrototype?.ID == "OperatingTable")
                UpdateTableDescription(uid, meta, description);
        }
    }

    private void UpdateTableDescription(EntityUid uid, MetaDataComponent meta, string? description)
    {
        // Leave map overrides and custom descriptions supplied during play intact.
        if (TryComp<LocalizedMapEntityComponent>(uid, out var map) && map.DescriptionId != null)
            return;

        var original = meta.EntityPrototype!.Description;
        if (meta.EntityDescription != original &&
            meta.EntityDescription != Loc.GetString("workstation-surgery-table-description") &&
            meta.EntityDescription != Loc.GetString("workstation-autopsy-table-description"))
            return;

        _metadata.SetEntityDescription(uid, description ?? original, meta);
    }
}
