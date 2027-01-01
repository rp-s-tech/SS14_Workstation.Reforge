using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;

namespace Content.Server.Workstation.Jobs;

/// <summary>Cards can outlive their station, including on paused or detached grids.</summary>
public sealed partial class StationRecordKeyCleanupSystem : EntitySystem
{
    [Dependency] private StationRecordKeyStorageSystem _keys = default!;

    [SubscribeLocalEvent]
    private void OnStationTerminating(Entity<StationRecordsComponent> station, ref EntityTerminatingEvent args)
    {
        // Clear the link while the station still has a network identity. RemoveKey
        // marks surviving cards dirty so clients also discard the obsolete link.
        var cards = AllEntityQuery<StationRecordKeyStorageComponent>();
        while (cards.MoveNext(out var uid, out var storage))
        {
            if (storage.Key?.OriginStation == station.Owner && !TerminatingOrDeleted(uid))
                _keys.RemoveKey((uid, storage));
        }
    }
}
