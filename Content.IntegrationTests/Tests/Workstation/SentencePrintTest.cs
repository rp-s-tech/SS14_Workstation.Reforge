#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared.CriminalRecords;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Security;
using Content.Shared.Station.Components;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class SentencePrintTest : GenpopSentenceTestBase
{
    private List<PaperComponent> Documents()
    {
        var documents = new List<PaperComponent>();
        var query = SEntMan.EntityQueryEnumerator<PaperComponent, MetaDataComponent>();
        while (query.MoveNext(out _, out var paper, out var metadata))
        {
            if (metadata.EntityPrototype?.ID == "WorkstationSentencePaper")
                documents.Add(paper);
        }

        return documents;
    }

    [TestCase(5)]
    [TestCase(0)]
    public async Task ReprintPreservesTheSelectedRecordAndOriginalSignature(int minutes)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var sentence = Prepare(minutes);
            var original = Documents().Single();
            var content = original.Content;
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var title = loc.GetString("ws-genpop-title", ("id", sentence.Key.Id));
            var duration = minutes == 0 ? loc.GetString("ws-genpop-life")
                : loc.GetString("ws-genpop-minutes", ("minutes", minutes));
            var author = SComp<MetaDataComponent>(sentence.Officer).EntityName;
            const string issuer = "Ирина Смирнова";
            Server.System<MetaDataSystem>().SetEntityName(sentence.Officer, issuer);

            var expires = sentence.Expiry.ExpireTime;
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.True);
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.False);
            var copy = Documents().Single(p => p != original);
            Assert.That(original.Content, Is.EqualTo(content));
            Assert.That(copy.Content, Does.Contain(issuer));
            foreach (var paper in new[] { original, copy })
            {
                Assert.That(paper.Content, Does.Contain(title).And.Contain(Prisoner).And.Contain(Crime));
                Assert.That(paper.Content, Does.Contain(duration).And.Contain(author));
                Assert.That(paper.EditingDisabled, Is.True);
                Assert.That(paper.StampState, Is.EqualTo("paper_stamp-warden"));
                Assert.That(paper.StampedBy, Is.Not.Empty);
            }

            Assert.That(sentence.Locker.Comp.LinkedId, Is.EqualTo(sentence.Card));
            Assert.That(sentence.Expiry.ExpireTime, Is.EqualTo(expires));
            Assert.That(sentence.File.Status, Is.EqualTo(SecurityStatus.Detained));
            Assert.That(sentence.File.History, Has.Count.EqualTo(1));
            Assert.That(sentence.Namesake.History, Is.Empty);
            Assert.That(sentence.Namesake.Status, Is.EqualTo(SecurityStatus.None));
        });
    }

    [Test]
    public async Task ReprintAfterCooldownReflectsAnExtensionWithoutRewritingOldPages()
    {
        await CreateTestMap();
        Case sentence = null!;
        PaperComponent[] issued = [];
        await Server.WaitAssertion(() =>
        {
            sentence = Prepare();
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.True);
            issued = Documents().ToArray();
            Assert.That(issued, Has.Length.EqualTo(2));
            Assert.That(sentence.Genpop.TryExtendSentence(sentence.Locker, sentence.Officer, sentence.Card, 5), Is.True);
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.False);
        });

        await RunSeconds(6);
        await Server.WaitAssertion(() =>
        {
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.True);
            var copy = Documents().Single(p => !issued.Contains(p));
            var loc = Server.ResolveDependency<ILocalizationManager>();
            Assert.That(copy.Content, Does.Contain(loc.GetString("ws-genpop-minutes", ("minutes", 10))));
            foreach (var old in issued)
                Assert.That(old.Content, Does.Contain(loc.GetString("ws-genpop-minutes", ("minutes", 5))));
        });
    }

    [Test]
    public async Task PowerLossAndMissingBadgeDoNotConsumeAReprint()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var sentence = Prepare();
            bool Print() => sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card);
            var power = SEntMan.EnsureComponent<ApcPowerReceiverComponent>(sentence.Locker.Owner);
            power.Powered = false;
            Assert.That(Print(), Is.False);
            power.Powered = true;
            var inventory = Server.System<InventorySystem>();
            Assert.That(inventory.TryUnequip(sentence.Officer, "id", out var badge), Is.True);
            Assert.That(Print(), Is.False);
            Assert.That(Documents(), Has.Count.EqualTo(1));
            Assert.That(inventory.TryEquip(sentence.Officer, badge!.Value, "id"), Is.True);
            Assert.That(Print(), Is.True);
            Assert.That(Documents(), Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task ForeignStationAndReusedRecordKeyCannotRetrieveAnotherSentence()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var sentence = Prepare();
            var stations = Server.System<ServerStationSystem>();
            var locker = sentence.Locker.Owner;
            var tracker = SComp<StationTrackerComponent>(locker);
            stations.SetStation((locker, tracker), SSpawn("TestBrigStation"));
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.False);
            stations.SetStation((locker, tracker), sentence.Station);

            var records = Server.System<StationRecordsSystem>();
            Assert.That(records.RemoveRecord(sentence.Key), Is.True);
            var replacement = new CriminalRecord { Status = SecurityStatus.Detained };
            records.AddRecordEntry(sentence.Key, new GeneralStationRecord { Name = Prisoner });
            records.AddRecordEntry(sentence.Key, replacement);
            Assert.That(sentence.Genpop.TryReprintSentence(sentence.Locker, sentence.Officer, sentence.Card), Is.False);
            Assert.That(Documents(), Has.Count.EqualTo(1));
            Assert.That(replacement.History, Is.Empty);
        });
    }
}
