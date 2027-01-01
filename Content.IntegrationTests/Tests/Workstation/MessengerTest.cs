#nullable enable
using System.Linq;
using Content.Client.Workstation.Messenger;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Access.Systems;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.Messenger;
using Content.Shared.CartridgeLoader;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.PDA;
using Content.Shared.Station.Components;
using Content.Shared.Workstation.CrewBank;
using Content.Shared.Workstation.Messenger;
using Robust.Client.UserInterface;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class MessengerTest : GameTest
{
    [SidedDependency(Side.Client)] private readonly IUserInterfaceManager _ui = null!;

    [TestCase(true)]
    [TestCase(false)]
    public async Task ClosePdaWithActiveMessenger(bool connected)
    {
        await Client.WaitAssertion(() =>
        {
            var tab = new MessengerFragment();
            _ui.WindowRoot.AddChild(tab);
            tab.ApplyState(new MessengerUiState
            {
                OwnerId = 1,
                OwnerName = "Research",
                Contacts = { new MessengerContact(2, "Bridge", "Captain") },
                Online = true,
            });
            if (!connected)
                tab.ApplyState(new MessengerUiState());

            // Match CartridgeLoaderBoundUserInterface.Dispose while the tab is still mounted.
#pragma warning disable CS0618
            tab.Dispose();
#pragma warning restore CS0618
            Assert.That(tab.Parent, Is.Null);
        });
    }

    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestMessengerStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    // Both stations deliberately share a map. A map-only check would leak contacts and network coverage.
    private EntityUid OnStation(string prototype, EntityUid station)
    {
        var uid = SSpawnAtPosition(prototype, TestMap!.GridCoords);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(uid);
        Server.System<ServerStationSystem>().SetStation((uid, tracker), station);
        return uid;
    }

    private ApcPowerReceiverComponent Telecom(EntityUid station, string prototype = "TelecomServerFilledCommon")
    {
        var power = SComp<ApcPowerReceiverComponent>(OnStation(prototype, station));
        power.Powered = true;
        return power;
    }

    private EntityUid Pda(EntityUid station, string name)
    {
        var uid = OnStation("PassengerPDA", station);
        var programs = Server.System<CartridgeLoaderSystem>().GetAllPrograms(uid);
        Assert.That(programs.Count(p => SEntMan.HasComponent<MessengerCartridgeComponent>(p)), Is.EqualTo(1));
        var id = SComp<PdaComponent>(uid).ContainedId;
        Assert.That(id, Is.Not.Null);
        Assert.That(Server.System<IdCardSystem>().TryChangeFullName(id!.Value, name), Is.True);
        return uid;
    }

    [TestCase("WorkstationCentComOperatorPDA")]
    [TestCase("CaptainPDA")]
    [TestCase("PassengerPDA")]
    public async Task MessengerHasItsOwnSlot(string prototype)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var uid = SSpawnAtPosition(prototype, TestMap!.GridCoords);
            var loader = Server.System<CartridgeLoaderSystem>();
            var disk = SComp<CartridgeLoaderComponent>(uid);
            Assert.That(disk.DiskSpace, Is.EqualTo(10));
            Assert.That(loader.InstallMessenger((uid, disk)), Is.False);
            Assert.That(loader.InstallCrewBank((uid, disk)), Is.False);
            Assert.That(disk.DiskSpace, Is.EqualTo(10));
            var programs = loader.GetPreinstalledPrograms(uid);
            Assert.That(programs.Count(p => SEntMan.HasComponent<MessengerCartridgeComponent>(p)), Is.EqualTo(1));
            Assert.That(programs.Count(p => SEntMan.HasComponent<CrewBankCartridgeComponent>(p)), Is.EqualTo(1));
            if (prototype == "WorkstationCentComOperatorPDA")
                Assert.That(loader.UsedDiskSpace(uid), Is.EqualTo(10));
        });
    }

    [Test]
    public async Task OnlyTheSelectedCardReceivesTheMessage()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<MessengerSystem>();
            var station = SSpawn("TestMessengerStation");
            Telecom(station);
            var alice = Pda(station, "Анна");
            var bob = Pda(station, "Борис");
            var namesake = Pda(station, "Борис");
            var sender = system.GetState(alice);
            var recipient = system.GetState(bob);
            var other = system.GetState(namesake);
            Assert.That(sender.Online, Is.True);
            Assert.That(recipient.OwnerId, Is.Not.EqualTo(other.OwnerId));
            Assert.That(sender.Contacts.Select(c => c.Id), Is.EquivalentTo(new[] { recipient.OwnerId, other.OwnerId }));

            const string text = "Встречаемся у бара.";
            Assert.That(system.TrySend(alice, sender.OwnerId, recipient.OwnerId, text), Is.True);
            Assert.That(system.TrySend(alice, sender.OwnerId, recipient.OwnerId, "Повтор"), Is.False);
            var outgoing = system.GetState(alice).History.Single();
            var incoming = system.GetState(bob).History.Single();
            Assert.That(outgoing.Outgoing, Is.True);
            Assert.That(outgoing.PeerId, Is.EqualTo(recipient.OwnerId));
            Assert.That(outgoing.Text, Is.EqualTo(text));
            Assert.That(incoming.Outgoing, Is.False);
            Assert.That(incoming.PeerId, Is.EqualTo(sender.OwnerId));
            Assert.That(incoming.PeerName, Is.EqualTo(sender.OwnerName));
            Assert.That(incoming.Text, Is.EqualTo(text));
            Assert.That(system.GetState(namesake).History, Is.Empty);
        });
    }

    [Test]
    public async Task CoverageRequiresLocalPoweredCommonChannel()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<MessengerSystem>();
            var station = SSpawn("TestMessengerStation");
            var other = SSpawn("TestMessengerStation");
            var alice = Pda(station, "Анна");
            var bob = Pda(station, "Борис");
            var foreign = Pda(other, "Вера");
            Telecom(other);
            Telecom(station, "TelecomServerFilledCargo");
            var remote = system.GetState(foreign);
            Assert.That(remote.Online, Is.True);
            Assert.That(system.GetState(alice).Online, Is.False);

            var power = Telecom(station);
            var sender = system.GetState(alice);
            var recipient = system.GetState(bob);
            Assert.That(sender.Contacts.Single().Id, Is.EqualTo(recipient.OwnerId));
            Assert.That(system.TrySend(alice, sender.OwnerId, remote.OwnerId, "Чужая станция"), Is.False);
            Assert.That(system.TrySend(alice, sender.OwnerId, recipient.OwnerId, "Доставлено"), Is.True);
            power.Powered = false;
            var offline = system.GetState(bob);
            Assert.That(offline.Online, Is.False);
            Assert.That(offline.Contacts, Is.Empty);
            Assert.That(offline.History.Single().Text, Is.EqualTo("Доставлено"));
            Assert.That(system.TrySend(bob, recipient.OwnerId, sender.OwnerId, "Нет сети"), Is.False);
            power.Powered = true;
            Assert.That(system.GetState(bob).Online, Is.True);
            Assert.That(system.TrySend(bob, recipient.OwnerId, sender.OwnerId, "Связь восстановлена"), Is.True);
            Assert.That(system.GetState(alice).History, Has.Count.EqualTo(2));
            Assert.That(system.GetState(foreign).History, Is.Empty);
        });
    }

    [Test]
    public async Task HistoryFollowsTheIdCardAndDoesNotCrossStations()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<MessengerSystem>();
            var slots = Server.System<ItemSlotsSystem>();
            var stations = Server.System<ServerStationSystem>();
            var station = SSpawn("TestMessengerStation");
            var other = SSpawn("TestMessengerStation");
            Telecom(station);
            Telecom(other);
            var alice = Pda(station, "Анна");
            var bob = Pda(station, "Борис");
            var spare = Pda(station, "Вера");
            var sender = system.GetState(alice);
            var recipient = system.GetState(bob);
            Assert.That(system.TrySend(alice, sender.OwnerId, recipient.OwnerId, "Личное"), Is.True);

            var bobSlot = SComp<PdaComponent>(bob).IdSlot;
            var spareSlot = SComp<PdaComponent>(spare).IdSlot;
            Assert.That(slots.TryEject(bob, bobSlot, null, out var bobCard), Is.True);
            var empty = system.GetState(bob);
            Assert.That(empty.OwnerId, Is.Zero);
            Assert.That(empty.History, Is.Empty);
            Assert.That(system.TrySend(bob, recipient.OwnerId, sender.OwnerId, "Без карты"), Is.False);
            Assert.That(slots.TryEject(spare, spareSlot, null, out var spareCard), Is.True);
            Assert.That(slots.TryInsert(bob, bobSlot, spareCard!.Value, null), Is.True);
            Assert.That(slots.TryInsert(spare, spareSlot, bobCard!.Value, null), Is.True);
            Assert.That(system.GetState(bob).History, Is.Empty);
            Assert.That(system.TrySend(bob, recipient.OwnerId, sender.OwnerId, "Старая форма"), Is.False);
            Assert.That(system.GetState(spare).OwnerId, Is.EqualTo(recipient.OwnerId));
            Assert.That(system.GetState(spare).History.Single().Text, Is.EqualTo("Личное"));

            stations.SetStation(spare, other);
            var moved = system.GetState(spare);
            Assert.That(moved.OwnerId, Is.Not.EqualTo(recipient.OwnerId));
            Assert.That(moved.Online, Is.True);
            Assert.That(moved.History, Is.Empty);
            Assert.That(system.GetState(alice).Contacts.Any(c => c.Id == recipient.OwnerId), Is.False);
            stations.SetStation(spare, station);
            Assert.That(system.GetState(spare).History.Single().Text, Is.EqualTo("Личное"));
        });
    }

    [Test]
    public async Task ReassignmentInvalidatesStaleAddressesButPromotionDoesNot()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<MessengerSystem>();
            var cards = Server.System<IdCardSystem>();
            var station = SSpawn("TestMessengerStation");
            Telecom(station);
            var alice = Pda(station, "Анна");
            var bob = Pda(station, "Борис");
            var sender = system.GetState(alice);
            var recipient = system.GetState(bob);
            Assert.That(system.TrySend(bob, recipient.OwnerId, sender.OwnerId, "Проверка"), Is.True);
            var card = SComp<PdaComponent>(bob).ContainedId!.Value;
            Assert.That(cards.TryChangeJobTitle(card, "Инженер"), Is.True);
            var promoted = system.GetState(bob);
            Assert.That(promoted.OwnerJob, Is.EqualTo("Инженер"));
            Assert.That(promoted.OwnerId, Is.EqualTo(recipient.OwnerId));
            Assert.That(promoted.History, Has.Count.EqualTo(1));
            Assert.That(cards.TryChangeFullName(card, "Вера"), Is.True);
            var reassigned = system.GetState(bob);
            Assert.That(reassigned.OwnerId, Is.Not.EqualTo(recipient.OwnerId));
            Assert.That(reassigned.History, Is.Empty);
            Assert.That(system.TrySend(alice, sender.OwnerId, recipient.OwnerId, "Старый адрес"), Is.False);
            Assert.That(system.TrySend(alice, sender.OwnerId, int.MaxValue, "Неизвестный адрес"), Is.False);
            Assert.That(system.TrySend(alice, sender.OwnerId, sender.OwnerId, "Себе"), Is.False);
            Assert.That(system.TrySend(alice, sender.OwnerId, reassigned.OwnerId, "   "), Is.False);
            var tooLong = new string('я', MessengerUiMessage.MaxLength + 1);
            Assert.That(system.TrySend(alice, sender.OwnerId, reassigned.OwnerId, tooLong), Is.False);
            Assert.That(system.GetState(bob).History, Is.Empty);
            Assert.That(system.TrySend(alice, sender.OwnerId, reassigned.OwnerId, "Новый адрес"), Is.True);
            Assert.That(system.GetState(bob).History.Single().Text, Is.EqualTo("Новый адрес"));
        });
    }
}
