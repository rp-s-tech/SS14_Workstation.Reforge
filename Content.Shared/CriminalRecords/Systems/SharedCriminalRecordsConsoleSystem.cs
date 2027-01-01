using Content.Shared.Access.Systems;
using Content.Shared.IdentityManagement;
using Content.Shared.Inventory;
using Content.Shared.Security;
using Content.Shared.Security.Components;
using Content.Shared.Station;
using Content.Shared.Station.Systems;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;

namespace Content.Shared.CriminalRecords.Systems;

public abstract partial class SharedCriminalRecordsConsoleSystem : EntitySystem
{
    [Dependency] private SharedCriminalRecordsSystem _criminalRecords = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedIdCardSystem _cards = default!;

    /// <summary>
    /// Checks if the new identity's name has a criminal record attached to it, and gives the entity the icon that
    /// belongs to the status if it does.
    /// </summary>
    public void CheckNewIdentity(EntityUid uid)
    {
        var name = Identity.Name(uid, EntityManager);
        var xform = Transform(uid);

        var station = _station.GetOwningStation(uid) ?? _station.GetStationInMap(xform.MapID);

        if (station != null && HasComp<StationRecordsComponent>(station) &&
            FindIdentityRecord(uid, station.Value, name) is { } id)
        {
            if (_records.TryGetRecord<CriminalRecord>(new StationRecordKey(id, station.Value),
                    out var record))
            {
                if (record.Status != SecurityStatus.None)
                {
                    _criminalRecords.SetCriminalIcon(name, record.Status, uid);
                    return;
                }
            }
        }
        RemComp<CriminalRecordComponent>(uid);
    }

    private uint? FindIdentityRecord(EntityUid uid, EntityUid station, string name)
    {
        if (_inventory.TryGetSlotEntity(uid, "id", out var item) &&
            _cards.TryGetIdCard(item.Value, out var card) && card.Comp.FullName == name &&
            TryComp<StationRecordKeyStorageComponent>(card.Owner, out var storage) && storage.Key is { } key)
            return key.OriginStation == station && _records.RecordName(key) == name ? key.Id : null;

        // Without a visible, registered ID retain the original name lookup only for unique names.
        uint? result = null;
        foreach (var (id, person) in _records.GetRecordsOfType<GeneralStationRecord>(station))
        {
            if (person.Name != name)
                continue;
            if (result != null)
                return null;
            result = id;
        }

        return result;
    }
}
