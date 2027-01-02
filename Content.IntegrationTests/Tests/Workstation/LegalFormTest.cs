using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Fax;
using Content.Server.Power.Components;
using Content.Server.Workstation.Legal;
using Content.Shared.Access.Systems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.Fax;
using Content.Shared.Fax.Components;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Preferences;
using Content.Shared.Station.Systems;
using Content.Shared.Storage;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class LegalFormTest : GameTest
{
    private const string Review = "WorkstationLegalSentenceReview";
    private const string Request = "WorkstationLegalCentComRequest";
    private const string Agent = "Алексей Волков";

    private EntityUid SpawnStaff(string job)
    {
        var actor = Server.System<StationSpawningSystem>().SpawnPlayerMob(
            TestMap!.GridCoords, job, new HumanoidCharacterProfile(), station: null);
        Server.System<MetaDataSystem>().SetEntityName(actor, Agent);
        Server.System<LegalFormsSystem>().IssueForms(actor, job);
        return actor;
    }

    private EntityUid InBackpack(EntityUid actor, string prototype)
    {
        Assert.That(Server.System<InventorySystem>().TryGetSlotEntity(actor, "back", out var bag), Is.True);
        return SComp<StorageComponent>(bag!.Value).StoredItems.Keys
            .Single(item => SComp<MetaDataComponent>(item).EntityPrototype?.ID == prototype);
    }

    [Test]
    public async Task OnlyInternalAffairsReceivesBothFormsWithoutExtraAccess()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            // A lawyer has the same desk access and character name, but a different job.
            SpawnStaff("Lawyer");
            Assert.That(SEntMan.EntityQuery<MetaDataComponent>()
                .Any(meta => meta.EntityPrototype?.ID is Review or Request), Is.False);

            var actor = SpawnStaff("IAA");
            var tags = Server.System<AccessReaderSystem>().FindAccessTags(actor).Select(tag => tag.Id).ToArray();
            Assert.That(tags, Does.Contain("Lawyer"));
            Assert.That(tags, Does.Not.Contain("Medical"));
            Assert.That(tags, Does.Not.Contain("Security"));
            Assert.That(tags, Does.Not.Contain("CentralCommand"));

            var loc = Server.ResolveDependency<ILocalizationManager>();
            foreach (var (prototype, key) in new[] { (Review, "ws-legal-sentence-review"), (Request, "ws-legal-centcom-request") })
            {
                var paper = SComp<PaperComponent>(InBackpack(actor, prototype));
                Assert.That(paper.Content, Does.StartWith(loc.GetString(key)).And.Contain(Agent));
                Assert.That(paper.EditingDisabled, Is.False);
                Assert.That(paper.StampedBy, Is.Empty);
            }
        });
    }

    [TestCase(Review, "FaxMachineBase")]
    [TestCase(Request, "FaxMachineCentcom")]
    public async Task FaxPrintsTheCompletedFormWithoutReplacingTheOriginal(string prototype, string destination)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = SpawnStaff("IAA");
            var original = InBackpack(actor, prototype);
            var content = SComp<PaperComponent>(original).Content + "\n№ 147 — Дело передано на рассмотрение.";
            Server.System<PaperSystem>().SetContent(original, content);

            var sender = SSpawnAtPosition("FaxMachineBase", TestMap!.GridCoords);
            var receiver = SSpawnAtPosition(destination, TestMap.GridCoords);
            SComp<ApcPowerReceiverComponent>(sender).Powered = true;
            SComp<ApcPowerReceiverComponent>(receiver).Powered = true;
            var source = SComp<FaxMachineComponent>(sender);
            var target = SComp<FaxMachineComponent>(receiver);
            var address = SComp<DeviceNetworkComponent>(receiver).Address;
            var fax = Server.System<FaxSystem>();
            source.FaxName = "АВД";
            source.KnownFaxes[address] = fax.GetFaxName(target);
            fax.SetDestination(sender, address);

            var slots = Server.System<ItemSlotsSystem>();
            slots.SetLock(sender, source.PaperSlot, false);
            Assert.That(slots.TryInsert(sender, source.PaperSlot, original, actor), Is.True);
            fax.Update(source.InsertionTime);
            fax.Send(sender, source, new FaxSendMessage { Actor = actor });
            var sent = target.PrintingQueue.Single();
            Assert.That(sent.PrototypeId.Id, Is.EqualTo(prototype));
            Assert.That(sent.Content, Does.StartWith(content));
            Assert.That(sent.SenderFaxName, Is.EqualTo("АВД"));

            var papers = SEntMan.EntityQuery<PaperComponent>().ToHashSet();
            fax.Update(0f);
            fax.Update(target.PrintingTime);
            Assert.That(target.PrintingQueue, Is.Empty);
            var copy = SEntMan.EntityQuery<PaperComponent>().Single(p => !papers.Contains(p));
            Assert.That(copy.Content, Is.EqualTo(sent.Content));
            Assert.That(copy.StampedBy, Is.Empty);
            Assert.That(source.PaperSlot.Item, Is.EqualTo(original));
            Assert.That(SComp<PaperComponent>(original).Content, Is.EqualTo(content));
        });
    }
}
