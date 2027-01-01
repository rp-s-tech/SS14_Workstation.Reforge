using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Server.Station.Systems;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Events;
using Content.Shared.StationRecords.Systems;
using Content.Shared.Workstation.Medical;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.Medical;

/// <summary>Keep private notes off the auto-networked station record set. IDs are local to this station.</summary>
[RegisterComponent]
public sealed partial class MedicalRecordsComponent : Component
{
    public readonly Dictionary<uint, List<MedicalNote>> Notes = new();
}

public sealed partial class MedicalRecordsConsoleSystem : EntitySystem
{
    [Dependency] private MedicalRecordsAccessSystem _access = default!;
    [Dependency] private MedicalFormSystem _forms = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const MedicalRecordsConsoleKey Key = MedicalRecordsConsoleKey.Key;

    public override void Initialize()
    {
        base.Initialize();
        Subs.BuiEvents<MedicalRecordsConsoleComponent>(Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
            subs.Event<BoundUIClosedEvent>(OnClosed);
            subs.Event<MedicalRecordsRefresh>(OnRefresh);
            subs.Event<MedicalRecordsSelect>(OnSelect);
            subs.Event<MedicalRecordsAddNote>(OnAddNote);
            subs.Event<MedicalRecordsPrint>(OnPrint);
        });

        SubscribeLocalEvent<RecordRemovedEvent>(OnRemoved);
        SubscribeLocalEvent<RecordModifiedEvent>(OnModified);
        SubscribeLocalEvent<GeneralRecordCreatedEvent>(OnCreated);
    }

    private void OnOpened(Entity<MedicalRecordsConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (TryAccess(ent, args.Actor, out var device))
            device.Selections[args.Actor] = null;
    }

    private void OnClosed(Entity<MedicalRecordsConsoleComponent> ent, ref BoundUIClosedEvent args)
    {
        ent.Comp.Selections.Remove(args.Actor);
    }

    private void OnRefresh(Entity<MedicalRecordsConsoleComponent> ent, ref MedicalRecordsRefresh msg)
    {
        SendState(ent, msg.Actor);
    }

    private void OnSelect(Entity<MedicalRecordsConsoleComponent> ent, ref MedicalRecordsSelect msg)
    {
        TrySelect(ent, msg.Actor, msg.Key);
    }

    private void OnPrint(Entity<MedicalRecordsConsoleComponent> ent, ref MedicalRecordsPrint msg)
    {
        var printed = TryPrint(ent, msg.Actor, msg.Key, msg.Kind);
        if (_ui.IsUiOpen(ent.Owner, Key, msg.Actor))
            _ui.ServerSendUiMessage(ent.Owner, Key,
                new MedicalPrintResult(printed, ent.Comp.NextPrint - _timing.CurTime), msg.Actor);
    }

    private void OnAddNote(Entity<MedicalRecordsConsoleComponent> ent, ref MedicalRecordsAddNote msg)
    {
        var accepted = TryAddNote(ent, msg.Actor, msg.Key, msg.Text);
        if (_ui.IsUiOpen(ent.Owner, Key, msg.Actor))
            _ui.ServerSendUiMessage(ent.Owner, Key, new MedicalRecordsNoteAccepted(msg.RequestId, accepted), msg.Actor);
    }

    private bool TryAccess(EntityUid console, EntityUid actor, [NotNullWhen(true)] out MedicalRecordsConsoleComponent? device)
    {
        if (!TryComp(console, out device) || !_ui.IsUiOpen(console, Key, actor))
            return false;

        if (_access.CanUse(console, actor))
            return true;

        _ui.CloseUi(console, Key, actor);
        _popup.PopupEntity(Loc.GetString("medical-records-denied"), console, actor);
        return false;
    }

    private EntityUid? Station(EntityUid console) =>
        _stations.GetOwningStation(console) is { } station && HasComp<StationRecordsComponent>(station)
            ? station
            : null;

    public bool TrySelect(EntityUid console, EntityUid actor, uint key)
    {
        if (!TryAccess(console, actor, out var device))
            return false;

        StationRecordKey? selected = null;
        if (Station(console) is { } station &&
            _records.TryGetRecord<GeneralStationRecord>(new StationRecordKey(key, station), out _))
            selected = new StationRecordKey(key, station);

        device.Selections[actor] = selected;
        SendState(console, actor);
        return selected != null;
    }

    // Bind writes to both the current station and the patient last selected by this specific operator.
    private bool TryPatient(MedicalRecordsConsoleComponent device, EntityUid actor, EntityUid station, uint key,
        [NotNullWhen(true)] out GeneralStationRecord? patient)
    {
        patient = null;
        return device.Selections.GetValueOrDefault(actor) is { } selected &&
            selected.OriginStation == station && selected.Id == key &&
            _records.TryGetRecord(selected, out patient);
    }

    public bool TryAddNote(EntityUid console, EntityUid actor, uint key, string text)
    {
        if (!TryAccess(console, actor, out var device) || Station(console) is not { } station ||
            !TryPatient(device, actor, station, key, out _))
            return false;

        if (!MedicalRecordsConsoleComponent.ValidNote(text))
        {
            _popup.PopupEntity(Loc.GetString("medical-records-invalid-note"), console, actor);
            return false;
        }

        var records = EnsureComp<MedicalRecordsComponent>(station);
        if (!records.Notes.TryGetValue(key, out var notes))
            records.Notes[key] = notes = new List<MedicalNote>();

        if (notes.Count >= MedicalRecordsConsoleComponent.MaxNotes)
        {
            _popup.PopupEntity(Loc.GetString("medical-records-full"), console, actor);
            return false;
        }

        notes.Add(new MedicalNote(Name(actor), text.Trim(), _ticker.RoundDuration()));
        RefreshViewers(station, key);
        return true;
    }

    public bool TryPrint(EntityUid console, EntityUid actor, uint? key, MedicalFormKind kind)
    {
        if (!TryAccess(console, actor, out var device) || Station(console) is not { } station ||
            !Enum.IsDefined(kind))
            return false;

        GeneralStationRecord? patient = null;
        if (key is { } id && !TryPatient(device, actor, station, id, out patient))
            return false;

        if (device.NextPrint > _timing.CurTime)
        {
            _popup.PopupEntity(Loc.GetString("medical-records-print-cooldown"), console, actor);
            return false;
        }

        var notes = kind == MedicalFormKind.Record && key is { } selected ? GetNotes(station, selected) : null;
        if (_forms.Print(console, kind, patient, notes) == null)
            return false;

        device.NextPrint = _timing.CurTime + TimeSpan.FromSeconds(5);
        return true;
    }

    private List<MedicalNote>? GetNotes(EntityUid station, uint key) =>
        TryComp(station, out MedicalRecordsComponent? records) ? records.Notes.GetValueOrDefault(key) : null;

    private void SendState(EntityUid console, EntityUid actor)
    {
        if (!TryAccess(console, actor, out var device))
            return;

        var state = new MedicalRecordsConsoleState();
        if (Station(console) is { } station)
        {
            state.RecordListing = new Dictionary<uint, string>();
            foreach (var (id, crew) in _records.GetRecordsOfType<GeneralStationRecord>(station))
                state.RecordListing[id] = crew.Name;

            if (device.Selections.GetValueOrDefault(actor) is { } selected &&
                TryPatient(device, actor, station, selected.Id, out var patient))
            {
                state.SelectedKey = selected.Id;
                state.StationRecord = patient with { DNA = null, Fingerprint = null };
                if (GetNotes(station, selected.Id) is { } notes)
                    state.Notes.AddRange(notes);
            }
        }

        if (state.SelectedKey == null)
            device.Selections[actor] = null;

        _ui.ServerSendUiMessage(console, Key, state, actor);
    }

    private void OnRemoved(ref RecordRemovedEvent ev)
    {
        if (TryComp(ev.Station, out MedicalRecordsComponent? records))
            records.Notes.Remove(ev.Key.Id);

        RefreshViewers(ev.Station);
    }

    private void OnModified(ref RecordModifiedEvent ev) => RefreshViewers(ev.Station);
    private void OnCreated(ref GeneralRecordCreatedEvent ev) => RefreshViewers(ev.Station);

    private void RefreshViewers(EntityUid station, uint? onlyPatient = null)
    {
        var query = EntityQueryEnumerator<MedicalRecordsConsoleComponent>();
        while (query.MoveNext(out var console, out var device))
        {
            if (device.Selections.Count == 0 || Station(console) != station)
                continue;

            // Losing access closes the UI and removes its entry during delivery.
            foreach (var (actor, selected) in device.Selections.ToArray())
            {
                if (onlyPatient == null || selected?.Id == onlyPatient)
                    SendState(console, actor);
            }
        }
    }
}
