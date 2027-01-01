using Content.Server.Popups;
using Content.Shared.Interaction;
using Content.Shared.Labels.EntitySystems;
using Content.Shared.Paper;
using Content.Shared.Storage.Components;
using Content.Shared.Xenoarchaeology.Artifact.Components;

namespace Content.Server.Workstation.CentCom;

public sealed partial class ResponseSystem
{
    [Dependency] private LabelSystem _labels = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private PopupSystem _popup = default!;

    private void OnIntake(Entity<ResponseIntakeComponent> terminal, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        var count = Scan(terminal.Owner);
        var message = count == 0 ? Loc.GetString("ws-artifact-rejected")
            : Loc.GetString("ws-artifact-accepted", ("count", count));
        _popup.PopupEntity(message, terminal.Owner, args.User);
    }

    /// <summary>Both crate and receiver must be on the actual destination grid, not a docked shuttle.</summary>
    internal int Scan(EntityUid terminal)
    {
        if (!HasComp<ResponseIntakeComponent>(terminal) || !Transform(terminal).Anchored
            || Transform(terminal).GridUid is not { } grid)
            return 0;

        var count = 0;
        var nearby = _lookup.GetEntitiesInRange<EntityStorageComponent>(Transform(terminal).Coordinates, 2f);
        foreach (var (uid, _) in nearby)
        {
            if (Transform(uid).GridUid != grid || !_interaction.InRangeUnobstructed(terminal, uid, 2f)
                || !TryReadCrate(uid, out var item, out var report))
                continue;

            foreach (var (station, mission) in _missions)
            {
                if (mission.Stage != Phase.Research || mission.Destination != grid
                    || _emergency.GetCentcommGrid(station) != grid
                    || !mission.Pending.Contains(item) || !mission.Studied.Contains(item)
                    || !mission.Reports.Add(report))
                    continue;

                mission.Pending.Remove(item);
                count++;
                if (mission.Pending.Count == 0)
                {
                    _missions.Remove(station);
                    Announce(station, "ws-artifact-finished");
                }
                else
                    Announce(station, "ws-artifact-remaining", mission.Pending.Count);
                break;
            }
        }

        return count;
    }

    // One report per object. Scientific accuracy and the shuttle design are reviewed by the operator.
    internal bool TryReadCrate(EntityUid crate, out EntityUid item, out EntityUid report)
    {
        item = report = default;
        if (!TryComp<EntityStorageComponent>(crate, out var storage) || storage.Open
            || Prototype(crate)?.ID != "CrateArtifactContainer"
            || storage.Contents.ContainedEntities.Count != 1
            || !HasComp<XenoArtifactComponent>(storage.Contents.ContainedEntities[0])
            || !_labels.TryGetLabel<PaperComponent>(crate, out var paper)
            || paper.Value.Comp.Content.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length < 3)
            return false;

        item = storage.Contents.ContainedEntities[0];
        report = paper.Value.Owner;
        return true;
    }
}
