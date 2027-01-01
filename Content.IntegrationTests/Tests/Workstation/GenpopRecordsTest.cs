#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.CriminalRecords.Systems;
using Content.Server.Power.Components;
using Content.Server.Security;
using Content.Server.Station.Systems;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.CriminalRecords;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Security;
using Content.Shared.Security.Components;
using Content.Shared.Station.Components;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Systems;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class GenpopRecordsTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestBrigStation
          name: Atlas
          parent: [BaseStation, BaseStationRecords]
        """;

    private const string Prisoner = "Алексей Волков";
    private const string Crime = "Кража инструмента";
    private EntityCoordinates Position => new(TestMap!.Grid.Owner, 0.5f, 0.5f);
    private StationRecordsSystem Records => Server.System<StationRecordsSystem>();
    private SharedIdCardSystem Cards => Server.System<SharedIdCardSystem>();
    private SharedHandsSystem Hands => Server.System<SharedHandsSystem>();

    private (EntityUid Station, EntityUid Officer, Entity<GenpopLockerComponent> Locker) SetupBrig()
    {
        var station = SSpawn("TestBrigStation");
        var location = new EntityCoordinates(TestMap!.Grid.Owner, 1.5f, 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, location, TestMap.Tile.Tile);
        var locker = SSpawnAtPosition("LockerPrisoner", location);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(locker);
        Server.System<ServerStationSystem>().SetStation((locker, tracker), station);

        var officer = SSpawnAtPosition("MobHuman", Position);
        var uniform = SSpawnAtPosition("ClothingUniformJumpsuitColorGrey", Position);
        var security = SSpawnAtPosition("SecurityIDCard", Position);
        var inventory = Server.System<InventorySystem>();
        Assert.That(inventory.TryEquip(officer, uniform, "jumpsuit"), Is.True);
        Assert.That(inventory.TryEquip(officer, security, "id"), Is.True);
        return (station, officer, (locker, SComp<GenpopLockerComponent>(locker)));
    }

    private (StationRecordKey Key, CriminalRecord File) Register(EntityUid station)
    {
        var key = Records.AddRecordEntry(station, new GeneralStationRecord { Name = Prisoner });
        Assert.That(key.IsValid(), Is.True);
        var file = new CriminalRecord();
        Records.AddRecordEntry(key, file);
        return (key, file);
    }

    private EntityUid HoldCard(EntityUid officer, StationRecordKey key, string prototype = "PassengerIDCard")
    {
        var card = SSpawnAtPosition(prototype, Position);
        Cards.TryChangeFullName(card, Prisoner);
        Records.SetIdKey(card, key);
        Assert.That(Hands.TryPickup(officer, card), Is.True);
        return card;
    }

    private GenpopLockerIdConfiguredMessage Request(EntityUid card, StationRecordKey key) =>
        new(Prisoner, 5, Crime)
        {
            Record = (SEntMan.GetNetEntity(card), SEntMan.GetNetEntity(key.OriginStation), key.Id),
        };

    private Entity<ExpireIdCardComponent> Sentence(Entity<GenpopLockerComponent> locker)
    {
        Assert.That(locker.Comp.LinkedId, Is.Not.Null);
        var id = locker.Comp.LinkedId!.Value;
        Assert.That(SComp<IdCardComponent>(id).FullName, Is.EqualTo(Prisoner));
        Assert.That(SComp<GenpopIdCardComponent>(id).Crime, Is.EqualTo(Crime));
        return (id, SComp<ExpireIdCardComponent>(id));
    }

    [Test]
    public async Task OnlyTheSelectedNamesakeReceivesTheSentenceAndDischarge()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (_, namesake) = Register(station);
            var (key, target) = Register(station);
            var card = HoldCard(officer, key);
            var request = Request(card, key);
            var genpop = Server.System<GenpopSystem>();
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.True);
            var sentence = Sentence(locker);
            Assert.That(sentence.Comp.Permanent, Is.False);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.Detained));
            Assert.That(target.History.Single().Crime, Does.Contain(Crime));
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.False);
            Assert.That(locker.Comp.LinkedId, Is.EqualTo(sentence.Owner));
            Assert.That(target.History.Count, Is.EqualTo(1));
            var paper = SEntMan.EntityQuery<PaperComponent>().Single(p => p.Content.Contains(Crime));
            Assert.That(paper.Content, Does.Contain(Prisoner));
            Assert.That(paper.EditingDisabled, Is.True);
            Assert.That(paper.StampState, Is.EqualTo("paper_stamp-warden"));
            Assert.That(paper.StampedBy, Is.Not.Empty);

            Assert.That(Hands.TryDrop(officer, card), Is.True);
            Assert.That(Cards.ExpireId(sentence), Is.True);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.Discharged));
            Assert.That(target.History.Count, Is.EqualTo(2));
            Assert.That(Cards.ExpireId(sentence), Is.False);
            Assert.That(target.History.Count, Is.EqualTo(2));
            Assert.That(namesake.Status, Is.EqualTo(SecurityStatus.None));
            Assert.That(namesake.History, Is.Empty);
        });
    }

    [Test]
    public async Task SwappedCardChangedKeyAndForeignRecordCannotFallBackToName()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (key, local) = Register(station);
            var (foreignKey, foreign) = Register(SSpawn("TestBrigStation"));
            Assert.That(key.Id, Is.EqualTo(foreignKey.Id));
            var genpop = Server.System<GenpopSystem>();
            var original = HoldCard(officer, key);
            var request = Request(original, key);
            Assert.That(Hands.TryDrop(officer, original), Is.True);
            var card = HoldCard(officer, key);
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.False);

            var prior = Request(card, key);
            Records.SetIdKey(card, foreignKey);
            Assert.That(genpop.TryConfigure(locker, officer, prior), Is.False);
            Assert.That(genpop.TryConfigure(locker, officer, Request(card, foreignKey)), Is.False);
            Records.SetIdKey(card, key);
            Cards.TryChangeFullName(card, "Пётр Волков");
            Assert.That(genpop.TryConfigure(locker, officer, prior), Is.False);
            Cards.TryChangeFullName(card, Prisoner);
            Assert.That(Records.RemoveRecord(key), Is.True);
            Assert.That(genpop.TryConfigure(locker, officer, prior), Is.False);
            Assert.That(locker.Comp.LinkedId, Is.Null);
            Assert.That(local.History, Is.Empty);
            Assert.That(foreign.History, Is.Empty);
            Assert.That(foreign.Status, Is.EqualTo(SecurityStatus.None));
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Any(p => p.Content.Contains(Crime)), Is.False);
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ExpiryPreservesWantedStatus(bool wantedBeforeSentencing)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (key, target) = Register(station);
            var card = HoldCard(officer, key);
            var criminal = Server.System<CriminalRecordsSystem>();
            const string reason = "Новое расследование";
            if (wantedBeforeSentencing)
                Assert.That(criminal.TryChangeStatus(key, SecurityStatus.Wanted, reason), Is.True);
            Assert.That(Server.System<GenpopSystem>().TryConfigure(locker, officer, Request(card, key)), Is.True);
            if (!wantedBeforeSentencing)
                Assert.That(criminal.TryChangeStatus(key, SecurityStatus.Wanted, reason), Is.True);
            Assert.That(Cards.ExpireId(Sentence(locker)), Is.True);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.Wanted));
            Assert.That(target.Reason, Is.EqualTo(reason));
        });
    }

    [Test]
    public async Task RecordLinkRequiresPowerAndTheOfficersOwnBadge()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (key, target) = Register(station);
            var card = HoldCard(officer, key, "SecurityIDCard");
            var request = Request(card, key);
            var genpop = Server.System<GenpopSystem>();
            var power = SEntMan.EnsureComponent<ApcPowerReceiverComponent>(locker.Owner);
            power.Powered = false;
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.False);
            power.Powered = true;
            var inventory = Server.System<InventorySystem>();
            Assert.That(inventory.TryUnequip(officer, "id", out var badge), Is.True);
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.False);
            Assert.That(locker.Comp.LinkedId, Is.Null);
            Assert.That(target.History, Is.Empty);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.None));
            Assert.That(inventory.TryEquip(officer, badge!.Value, "id"), Is.True);
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.True);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.Detained));
        });
    }

    [Test]
    public async Task RecreatedRecordDoesNotInheritAnOlderCardsDischarge()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (key, oldRecord) = Register(station);
            var card = HoldCard(officer, key);
            Assert.That(Server.System<GenpopSystem>().TryConfigure(locker, officer, Request(card, key)), Is.True);
            Assert.That(oldRecord.Status, Is.EqualTo(SecurityStatus.Detained));
            Assert.That(Records.RemoveRecord(key), Is.True);
            var replacement = new CriminalRecord { Status = SecurityStatus.Detained };
            Records.AddRecordEntry(key, new GeneralStationRecord { Name = Prisoner });
            Records.AddRecordEntry(key, replacement);
            Assert.That(Cards.ExpireId(Sentence(locker)), Is.True);
            Assert.That(replacement.Status, Is.EqualTo(SecurityStatus.Detained));
            Assert.That(replacement.History, Is.Empty);
        });
    }

    [Test]
    public async Task ClearingTheLockerRechecksAccessAndExpiresOnlyTheSelectedCard()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (_, officer, locker) = SetupBrig();
            var inventory = Server.System<InventorySystem>();
            var genpop = Server.System<GenpopSystem>();
            var request = new GenpopLockerIdConfiguredMessage(Prisoner, 5, Crime);
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.True);
            var first = Sentence(locker);
            var label = Server.ResolveDependency<ILocalizationManager>().GetString("genpop-locker-action-clear-id");
            var cancel = Server.System<SharedVerbSystem>().GetLocalVerbs(locker.Owner, officer, typeof(Verb))
                .Single(v => v.Text == label);
            Assert.That(cancel.Disabled, Is.False);
            var clear = cancel.Act!;
            Assert.That(inventory.TryUnequip(officer, "id", out var badge), Is.True);
            clear();
            Assert.That(first.Comp.Expired, Is.False);
            Assert.That(locker.Comp.LinkedId, Is.EqualTo(first.Owner));

            Assert.That(inventory.TryEquip(officer, badge!.Value, "id"), Is.True);
            clear();
            Assert.That(first.Comp.Expired, Is.True);
            Assert.That(locker.Comp.LinkedId, Is.Null);
            Assert.That(genpop.TryConfigure(locker, officer, request), Is.True);
            var second = Sentence(locker);
            clear();
            Assert.That(locker.Comp.LinkedId, Is.EqualTo(second.Owner));
            Assert.That(second.Comp.Expired, Is.False);
        });

        // Expiring the first card emits speech and locker events. Process them
        // while the test map is still alive, before the pair checks for leaks.
        await Pair.RunUntilSynced();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task UnlinkedSentenceStillWorksWithoutWritingARecord(bool holdingCard)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, officer, locker) = SetupBrig();
            var (key, target) = Register(station);
            if (holdingCard)
                HoldCard(officer, key);

            var request = new GenpopLockerIdConfiguredMessage(Prisoner, 0, Crime);
            Assert.That(Server.System<GenpopSystem>().TryConfigure(locker, officer, request), Is.True);
            Assert.That(Sentence(locker).Comp.Permanent, Is.True);
            Assert.That(target.History, Is.Empty);
            Assert.That(target.Status, Is.EqualTo(SecurityStatus.None));
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Any(p => p.Content.Contains(Crime)), Is.False);
        });
    }
}
