using System.Linq;
using Content.Server.Access.Systems;
using Content.Server.CriminalRecords.Systems;
using Content.Server.Hands.Systems;
using Content.Server.Power.EntitySystems;
using Content.Server.Station.Systems;
using Content.Shared.CriminalRecords;
using Content.Shared.GameTicking;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Security;
using Content.Shared.Security.Components;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Robust.Shared.Utility;

namespace Content.Server.Security;

public sealed partial class GenpopSystem
{
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private CriminalRecordsSystem _criminal = default!;
    [Dependency] private PaperSystem _paper = default!;
    [Dependency] private PowerReceiverSystem _power = default!;

    // Keyed by the newly issued prisoner ID, never by its bearer or the name on the original ID.
    private readonly Dictionary<EntityUid, Sentence> _sentences = new();

    private sealed record Sentence(StationRecordKey Key, CriminalRecord File)
    {
        public bool OwnsDetention;
        public string Completion = "ws-genpop-served";
        public string? Officer;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GenpopIdCardComponent, IdCardExpiredEvent>(OnExpired);
        SubscribeLocalEvent<GenpopIdCardComponent, ComponentRemove>(OnCardRemoved);
        SubscribeLocalEvent<CriminalStatusChangedEvent>(OnStatusChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _sentences.Clear());
    }

    // The confiscated ID itself may have Security access. Never count that as the officer's badge.
    private bool HasSecurityBadge(EntityUid officer) =>
        _inventory.TryGetSlotEntity(officer, "id", out var item) &&
        IdCard.TryGetIdCard(item.Value, out var badge) &&
        AccessReader.FindAccessTags(officer, [badge.Owner]).Contains("Security");

    protected override bool CanManageSentence(EntityUid card, EntityUid actor) =>
        !_sentences.ContainsKey(card) || HasSecurityBadge(actor);

    protected override bool ValidateRecord(Entity<GenpopLockerComponent> ent, EntityUid actor,
        GenpopLockerIdConfiguredMessage args)
    {
        if (args.Record is not { } expected || !HasSecurityBadge(actor) || !_power.IsPowered(ent.Owner) ||
            _hands.GetActiveItem(actor) is not { } held || !IdCard.TryGetIdCard(held, out var card) ||
            GetNetEntity(card.Owner) != expected.Card || card.Comp.FullName != args.Name ||
            !TryComp<StationRecordKeyStorageComponent>(card.Owner, out var storage) ||
            storage.Key is not { } key || key.Id != expected.Id ||
            _stations.GetOwningStation(ent.Owner) != key.OriginStation ||
            !HasComp<StationRecordsComponent>(key.OriginStation) || GetNetEntity(key.OriginStation) != expected.Station ||
            _records.RecordName(key) != args.Name || !_records.TryGetRecord<CriminalRecord>(key, out _) ||
            args.Name.Any(char.IsControl) || args.Crime.Any(char.IsControl))
            return false;

        return !_sentences.Values.Any(sentence => sentence.Key.Equals(key));
    }

    private void RegisterSentence(EntityUid card, EntityUid actor, GenpopLockerIdConfiguredMessage args,
        StationRecordKey key)
    {
        if (!_records.TryGetRecord<CriminalRecord>(key, out var file))
            return;

        var officer = Name(actor);
        var duration = args.Sentence == 0 ? Loc.GetString("ws-genpop-life")
            : Loc.GetString("ws-genpop-minutes", ("minutes", args.Sentence));
        var entry = Loc.GetString("ws-genpop-history", ("crime", args.Crime), ("duration", duration));
        _criminal.TryAddHistory(key, entry, officer);
        // A sentence is not permission to clear a warrant or to take ownership of an
        // unrelated detention. Only mark an otherwise free person as detained.
        var sentence = new Sentence(key, file);
        if (file.Status is SecurityStatus.None or SecurityStatus.Discharged)
            sentence.OwnsDetention = _criminal.TryChangeStatus(key, SecurityStatus.Detained, null, officer);
        else
            _records.Synchronize(key);

        _sentences.Add(card, sentence);
        var paper = SpawnAttachedTo("Paper", Transform(card).Coordinates);
        var document = Comp<PaperComponent>(paper);
        MetaDataSystem.SetEntityName(paper, Loc.GetString("ws-genpop-title", ("id", key.Id)));
        document.EditingDisabled = true;
        _paper.SetContent((paper, document), Loc.GetString("ws-genpop-document",
            ("station", FormattedMessage.EscapeText(Name(key.OriginStation))),
            ("id", key.Id), ("name", FormattedMessage.EscapeText(args.Name)),
            ("officer", FormattedMessage.EscapeText(officer)), ("duration", duration),
            ("crime", FormattedMessage.EscapeText(args.Crime))));
        _paper.TryStamp((paper, document), new StampDisplayInfo
        {
            StampedName = "ws-genpop-stamp",
            StampedColor = Color.FromHex("#bb3232"),
        }, "paper_stamp-warden");
    }

    private void OnStatusChanged(CriminalStatusChangedEvent args)
    {
        foreach (var sentence in _sentences.Values)
        {
            if (sentence.Key.Equals(args.Key))
                sentence.OwnsDetention = false;
        }
    }

    private bool IsOriginalFile(Sentence sentence) =>
        HasComp<StationRecordsComponent>(sentence.Key.OriginStation) &&
        _records.TryGetRecord<CriminalRecord>(sentence.Key, out var current) &&
        ReferenceEquals(current, sentence.File);

    protected override void OnSentenceAction(EntityUid card, EntityUid actor, string action)
    {
        if (!_sentences.TryGetValue(card, out var sentence) || !IsOriginalFile(sentence))
            return;

        if (action == "ws-genpop-reset")
        {
            _criminal.TryAddHistory(sentence.Key, Loc.GetString(action), Name(actor));
            _records.Synchronize(sentence.Key);
            return;
        }

        sentence.Completion = action;
        sentence.Officer = Name(actor);
    }

    private void OnExpired(EntityUid uid, GenpopIdCardComponent component, IdCardExpiredEvent args)
    {
        if (!_sentences.Remove(uid, out var sentence) || !IsOriginalFile(sentence))
            return;

        _criminal.TryAddHistory(sentence.Key, Loc.GetString(sentence.Completion), sentence.Officer);
        if (sentence.OwnsDetention && sentence.File.Status == SecurityStatus.Detained)
            _criminal.TryChangeStatus(sentence.Key, SecurityStatus.Discharged, null, sentence.Officer);
        else
            _records.Synchronize(sentence.Key);
    }

    private void OnCardRemoved(Entity<GenpopIdCardComponent> ent, ref ComponentRemove args)
    {
        // Destruction of the card is not evidence that the sentence was served.
        _sentences.Remove(ent.Owner);
    }
}
