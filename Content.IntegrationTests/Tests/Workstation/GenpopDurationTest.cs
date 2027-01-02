#nullable enable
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
using Content.Shared.Security;
using Content.Shared.Security.Components;
using Content.Shared.Station.Components;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public abstract class GenpopSentenceTestBase : GameTest
{
    protected const string Prisoner = "Алексей Волков";
    protected const string Crime = "Кража инструмента";
    protected EntityCoordinates Position => new(TestMap!.Grid.Owner, 0.5f, 0.5f);

    protected sealed record Case(
        EntityUid Station,
        EntityUid Officer,
        Entity<GenpopLockerComponent> Locker,
        EntityUid OriginalCard,
        EntityUid Card,
        StationRecordKey Key,
        CriminalRecord File,
        CriminalRecord Namesake,
        ExpireIdCardComponent Expiry,
        GenpopSystem Genpop);

    protected Case Prepare(int minutes = 5)
    {
        var station = SSpawn("TestBrigStation");
        var location = new EntityCoordinates(TestMap!.Grid.Owner, 1.5f, 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, location, TestMap.Tile.Tile);
        var locker = SSpawnAtPosition("LockerPrisoner", location);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(locker);
        Server.System<ServerStationSystem>().SetStation((locker, tracker), station);

        var officer = SSpawnAtPosition("MobHuman", Position);
        var inventory = Server.System<InventorySystem>();
        var uniform = SSpawnAtPosition("ClothingUniformJumpsuitColorGrey", Position);
        var badge = SSpawnAtPosition("SecurityIDCard", Position);
        Assert.That(inventory.TryEquip(officer, uniform, "jumpsuit"), Is.True);
        Assert.That(inventory.TryEquip(officer, badge, "id"), Is.True);

        // A lookup by name would incorrectly select the first file.
        var records = Server.System<StationRecordsSystem>();
        var other = records.AddRecordEntry(station, new GeneralStationRecord { Name = Prisoner });
        var namesake = new CriminalRecord();
        records.AddRecordEntry(other, namesake);
        var key = records.AddRecordEntry(station, new GeneralStationRecord { Name = Prisoner });
        var file = new CriminalRecord();
        records.AddRecordEntry(key, file);
        var original = SSpawnAtPosition("PassengerIDCard", Position);
        Server.System<SharedIdCardSystem>().TryChangeFullName(original, Prisoner);
        records.SetIdKey(original, key);
        Assert.That(Server.System<SharedHandsSystem>().TryPickup(officer, original), Is.True);

        var request = new GenpopLockerIdConfiguredMessage(Prisoner, minutes, Crime)
        {
            Record = (SEntMan.GetNetEntity(original), SEntMan.GetNetEntity(station), key.Id),
        };
        var genpop = Server.System<GenpopSystem>();
        Entity<GenpopLockerComponent> brig = (locker, SComp<GenpopLockerComponent>(locker));
        Assert.That(genpop.TryConfigure(brig, officer, request), Is.True);
        Assert.That(brig.Comp.LinkedId, Is.Not.Null);
        var card = brig.Comp.LinkedId!.Value;
        return new Case(station, officer, brig, original, card, key, file, namesake,
            SComp<ExpireIdCardComponent>(card), genpop);
    }
}

public sealed class GenpopDurationTest : GenpopSentenceTestBase
{
    [Test]
    public async Task PausingTheCardOnlyShiftsTheDeadlineNotTheSentenceLength()
    {
        await CreateTestMap();
        Case c = null!;
        TimeSpan end = default;
        await Server.WaitAssertion(() =>
        {
            c = Prepare();
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 5), Is.True);
            end = c.Expiry.ExpireTime!.Value;
            Server.System<MetaDataSystem>().SetEntityPaused(c.Card, true);
        });

        await RunSeconds(1f);
        await Server.WaitAssertion(() =>
        {
            var metadata = Server.System<MetaDataSystem>();
            var elapsed = metadata.GetPauseTime(c.Card);
            Assert.That(elapsed, Is.GreaterThan(TimeSpan.Zero));
            metadata.SetEntityPaused(c.Card, false);
            Assert.That(c.Expiry.ExpireTime, Is.EqualTo(end + elapsed));
            Assert.That(SComp<GenpopIdCardComponent>(c.Card).SentenceDuration, Is.EqualTo(TimeSpan.FromMinutes(10)));
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ExtensionCreditsTimeServedAndReleasePreservesAnyWarrant(bool wanted)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var c = Prepare();
            const string reason = "Другое расследование";
            if (wanted)
            {
                var records = Server.System<CriminalRecordsSystem>();
                Assert.That(records.TryChangeStatus(c.Key, SecurityStatus.Wanted, reason), Is.True);
            }

            // Two minutes have already been served. Extending must not restart the timer.
            var end = c.Expiry.ExpireTime!.Value - TimeSpan.FromMinutes(2);
            Server.System<SharedIdCardSystem>().SetExpireTime(c.Card, end);
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 1), Is.True);
            Assert.That(c.Expiry.ExpireTime, Is.EqualTo(end + TimeSpan.FromMinutes(1)));
            Assert.That(SComp<GenpopIdCardComponent>(c.Card).SentenceDuration, Is.EqualTo(TimeSpan.FromMinutes(6)));
            Assert.That(c.File.History.Count, Is.EqualTo(2));
            Assert.That(c.File.Status, Is.EqualTo(wanted ? SecurityStatus.Wanted : SecurityStatus.Detained));

            Assert.That(c.Genpop.TryReleaseSentence(c.Locker, c.Officer, c.Card), Is.True);
            Assert.That(c.Expiry.Expired, Is.True);
            Assert.That(c.File.Status, Is.EqualTo(wanted ? SecurityStatus.Wanted : SecurityStatus.Discharged));
            if (wanted)
                Assert.That(c.File.Reason, Is.EqualTo(reason));
            Assert.That(c.Genpop.TryReleaseSentence(c.Locker, c.Officer, c.Card), Is.False);
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 1), Is.False);
            Assert.That(c.File.History.Count, Is.EqualTo(3));
            Assert.That(c.Namesake.Status, Is.EqualTo(SecurityStatus.None));
            Assert.That(c.Namesake.History, Is.Empty);
        });
        await Pair.RunUntilSynced();
    }

    [Test]
    public async Task LimitsApplyToEachExtensionAndTheWholeSentence()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var c = Prepare(1380);
            bool Extend(int minutes) => c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, minutes);
            var end = c.Expiry.ExpireTime!.Value;
            Assert.That(Extend(-1), Is.False);
            Assert.That(Extend(0), Is.False);
            Assert.That(Extend(61), Is.False);
            Assert.That(Extend(int.MaxValue), Is.False);
            Assert.That(Extend(60), Is.True);
            Assert.That(Extend(1), Is.False);
            Assert.That(c.Expiry.ExpireTime, Is.EqualTo(end + TimeSpan.FromHours(1)));
            Assert.That(c.File.History.Count, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task PermanentSentenceCanOnlyBeReleased()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var c = Prepare(0);
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 5), Is.False);
            Assert.That(c.Expiry.Permanent, Is.True);
            Assert.That(c.Genpop.TryReleaseSentence(c.Locker, c.Officer, c.Card), Is.True);
            Assert.That(c.Expiry.Expired, Is.True);
            Assert.That(c.File.Status, Is.EqualTo(SecurityStatus.Discharged));
        });
        await Pair.RunUntilSynced();
    }

    [Test]
    public async Task ReachingTheDeadlineBeforeExpiryRunsCannotReopenTheCase()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var c = Prepare();
            Server.System<SharedIdCardSystem>().SetExpireTime(c.Card, SGameTiming.CurTime);
            Assert.That(c.Expiry.Expired, Is.False);
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 5), Is.False);
            Assert.That(c.Genpop.TryReleaseSentence(c.Locker, c.Officer, c.Card), Is.False);
            Assert.That(c.File.History.Count, Is.EqualTo(1));
        });
        await Pair.RunUntilSynced();
    }

    [Test]
    public async Task ChangesRequireTheIssuedCardCurrentBadgePowerAndOriginalStation()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var c = Prepare();
            var end = c.Expiry.ExpireTime;
            void Reject(EntityUid card)
            {
                Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, card, 3), Is.False);
                Assert.That(c.Genpop.TryReleaseSentence(c.Locker, c.Officer, card), Is.False);
                Assert.That(c.Expiry.ExpireTime, Is.EqualTo(end));
                Assert.That(c.Expiry.Expired, Is.False);
                Assert.That(c.File.History.Count, Is.EqualTo(1));
                Assert.That(c.File.Status, Is.EqualTo(SecurityStatus.Detained));
            }

            Reject(c.OriginalCard);
            var duplicate = SSpawnAtPosition("PrisonerIDCard", Position);
            Server.System<SharedIdCardSystem>().TryChangeFullName(duplicate, Prisoner);
            Reject(duplicate);
            var inventory = Server.System<InventorySystem>();
            Assert.That(inventory.TryUnequip(c.Officer, "id", out var badge), Is.True);
            Assert.That(inventory.TryEquip(c.Officer, duplicate, "id"), Is.True);
            Reject(c.Card);
            Assert.That(inventory.TryUnequip(c.Officer, "id"), Is.True);
            Assert.That(inventory.TryEquip(c.Officer, badge!.Value, "id"), Is.True);
            var power = SEntMan.EnsureComponent<ApcPowerReceiverComponent>(c.Locker.Owner);
            power.Powered = false;
            Reject(c.Card);
            power.Powered = true;
            var stations = Server.System<ServerStationSystem>();
            stations.SetStation(c.Locker.Owner, SSpawn("TestBrigStation"));
            Reject(c.Card);
            stations.SetStation(c.Locker.Owner, c.Station);
            Assert.That(c.Genpop.TryExtendSentence(c.Locker, c.Officer, c.Card, 3), Is.True);
        });
    }
}
