#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.Medical;
using Content.Shared.Inventory;
using Content.Shared.Medical.CrewMonitoring;
using Content.Shared.Paper;
using Content.Shared.Station.Components;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Systems;
using Content.Shared.Verbs;
using Content.Shared.Workstation.Medical;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class MedicalRecordsTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestMedicalRecordsStation
          name: Atlas
          parent: [BaseStation, BaseStationRecords]
        """;

    private const string Patient = "Алексей Волков";
    private const string FirstNote = "Перелом левой руки";
    private const string SecondNote = "Ожог правой ноги";
    private const MedicalRecordsConsoleKey UiKey = MedicalRecordsConsoleKey.Key;
    private StationRecordsSystem Records => Server.System<StationRecordsSystem>();
    private MedicalRecordsConsoleSystem Medical => Server.System<MedicalRecordsConsoleSystem>();
    private SharedUserInterfaceSystem Ui => Server.System<SharedUserInterfaceSystem>();
    private EntityCoordinates Position => new(TestMap!.Grid.Owner, 0.5f, 0.5f);

    private (EntityUid Station, EntityUid Console) SetupConsole(string prototype = "ComputerMedicalRecords")
    {
        var station = SSpawn("TestMedicalRecordsStation");
        var location = new EntityCoordinates(TestMap!.Grid.Owner, 1.5f, 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, location, TestMap.Tile.Tile);
        var console = SSpawnAtPosition(prototype, location);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(console);
        Server.System<ServerStationSystem>().SetStation((console, tracker), station);
        SComp<ApcPowerReceiverComponent>(console).Powered = true;
        Assert.That(Ui.HasUi(console, UiKey), Is.True);
        return (station, console);
    }

    private EntityUid Staff(string badge = "MedicalIDCard")
    {
        var actor = SSpawnAtPosition("MobHuman", Position);
        var uniform = SSpawnAtPosition("ClothingUniformJumpsuitColorGrey", Position);
        var card = SSpawnAtPosition(badge, Position);
        var inventory = Server.System<InventorySystem>();
        Assert.That(inventory.TryEquip(actor, uniform, "jumpsuit"), Is.True);
        Assert.That(inventory.TryEquip(actor, card, "id"), Is.True);
        return actor;
    }

    private uint Register(EntityUid station)
    {
        var key = Records.AddRecordEntry(station, new GeneralStationRecord { Name = Patient, Age = 36 });
        Assert.That(key.IsValid(), Is.True);
        return key.Id;
    }

    [TestCase("ComputerMedicalRecords")]
    [TestCase("ComputerCrewMonitoring")]
    public async Task MedicalAccessAndPowerAreRecheckedAfterOpening(string prototype)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole(prototype);
            if (prototype == "ComputerCrewMonitoring")
                Assert.That(Ui.HasUi(console, CrewMonitoringUIKey.Key), Is.True);

            var patient = Register(station);
            var passenger = Staff("PassengerIDCard");
            var doctor = Staff();
            var access = Server.System<MedicalRecordsAccessSystem>();
            Assert.That(access.CanUse(console, passenger), Is.False);
            Assert.That(access.CanUse(console, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.False);
            var verbs = Server.System<SharedVerbSystem>();
            var label = Server.ResolveDependency<ILocalizationManager>().GetString("ws-medical-records-open");
            Assert.That(verbs.GetLocalVerbs(console, passenger, typeof(AlternativeVerb)).Any(v => v.Text == label), Is.False);
            var open = verbs.GetLocalVerbs(console, doctor, typeof(AlternativeVerb)).Single(v => v.Text == label);
            open.Act!();
            Assert.That(Ui.IsUiOpen(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            var papers = SEntMan.EntityQuery<PaperComponent>().Count();

            Assert.That(Server.System<InventorySystem>().TryUnequip(doctor, "id", out var badge), Is.True);
            Assert.That(access.CanUse(console, doctor), Is.False);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, patient, MedicalFormKind.Record), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, null, MedicalFormKind.Referral), Is.False);
            Assert.That(Server.System<InventorySystem>().TryEquip(doctor, badge!.Value, "id"), Is.True);
            Assert.That(Ui.IsUiOpen(console, UiKey, doctor), Is.False);
            Assert.That(Ui.TryOpenUi(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            SComp<ApcPowerReceiverComponent>(console).Powered = false;
            Assert.That(access.CanUse(console, doctor), Is.False);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, patient, MedicalFormKind.Record), Is.False);
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Count(), Is.EqualTo(papers));
        });
    }

    [Test]
    public async Task DoctorsCanWorkOnNamesakesIndependentlyAndPrintOnlyTheirSelection()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole();
            var first = Register(station);
            var second = Register(station);
            var alice = Staff();
            var bob = Staff();
            Assert.That(Ui.TryOpenUi(console, UiKey, alice), Is.True);
            Assert.That(Ui.TryOpenUi(console, UiKey, bob), Is.True);
            Assert.That(Medical.TrySelect(console, alice, first), Is.True);
            Assert.That(Medical.TrySelect(console, bob, second), Is.True);
            Assert.That(Medical.TryAddNote(console, alice, second, FirstNote), Is.False);
            Assert.That(Medical.TryAddNote(console, alice, first, FirstNote), Is.True);
            Assert.That(Medical.TryAddNote(console, bob, second, SecondNote), Is.True);
            var notes = SComp<MedicalRecordsComponent>(station).Notes;
            Assert.That(notes[first].Single().Text, Is.EqualTo(FirstNote));
            Assert.That(notes[first].Single().Author, Is.Not.Empty);
            Assert.That(notes[second].Single().Text, Is.EqualTo(SecondNote));

            Assert.That(Medical.TryPrint(console, alice, second, MedicalFormKind.Record), Is.False);
            Assert.That(Medical.TryPrint(console, alice, first, MedicalFormKind.Record), Is.True);
            Assert.That(Medical.TryPrint(console, alice, first, MedicalFormKind.Record), Is.False);
            var paper = SEntMan.EntityQuery<PaperComponent>().Single(p => p.Content.Contains(Patient));
            Assert.That(paper.EditingDisabled, Is.True);
            Assert.That(paper.Content, Does.Contain(FirstNote).And.Not.Contain(SecondNote));
        });
    }

    [Test]
    public async Task InvalidNotesAndDeletedRecordsDoNotCreateOrRetainHistory()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole();
            var patient = Register(station);
            var doctor = Staff();
            Assert.That(Ui.TryOpenUi(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            Assert.That(Medical.TryAddNote(console, doctor, patient, "   "), Is.False);
            var tooLong = new string('я', MedicalRecordsConsoleComponent.MaxNoteLength + 1);
            Assert.That(Medical.TryAddNote(console, doctor, patient, tooLong), Is.False);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.True);
            var notes = SComp<MedicalRecordsComponent>(station).Notes;
            Assert.That(notes[patient].Single().Text, Is.EqualTo(FirstNote));
            Assert.That(Records.RemoveRecord(new StationRecordKey(patient, station)), Is.True);
            Assert.That(notes.ContainsKey(patient), Is.False);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, patient, MedicalFormKind.Record), Is.False);
        });
    }

    [Test]
    public async Task MovingConsoleRequiresReselectionEvenForTheSamePatientNumber()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole();
            var other = SSpawn("TestMedicalRecordsStation");
            var patient = Register(station);
            Assert.That(Register(other), Is.EqualTo(patient));
            var doctor = Staff();
            Assert.That(Ui.TryOpenUi(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.True);

            var tracker = SComp<StationTrackerComponent>(console);
            Server.System<ServerStationSystem>().SetStation((console, tracker), other);
            Assert.That(Medical.TryAddNote(console, doctor, patient, SecondNote), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, patient, MedicalFormKind.Record), Is.False);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            Assert.That(Medical.TryAddNote(console, doctor, patient, SecondNote), Is.True);
            Assert.That(SComp<MedicalRecordsComponent>(station).Notes[patient].Single().Text, Is.EqualTo(FirstNote));
            Assert.That(SComp<MedicalRecordsComponent>(other).Notes[patient].Single().Text, Is.EqualTo(SecondNote));
        });
    }

    [Test]
    public async Task FullRecordPrintsEveryNoteIntactOnReadOnlyPages()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole();
            var patient = Register(station);
            var doctor = Staff();
            Assert.That(Ui.TryOpenUi(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            var notes = Enumerable.Range(1, MedicalRecordsConsoleComponent.MaxNotes)
                .Select(i => $"Запись {i:D2}".PadRight(MedicalRecordsConsoleComponent.MaxNoteLength, 'я'))
                .ToArray();
            foreach (var note in notes)
                Assert.That(Medical.TryAddNote(console, doctor, patient, note), Is.True);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.False);
            Assert.That(Medical.TryPrint(console, doctor, patient, MedicalFormKind.Record), Is.True);
            var pages = SEntMan.EntityQuery<PaperComponent>().Where(p => p.Content.Contains(Patient)).ToArray();
            Assert.That(pages.Length, Is.GreaterThan(1));
            foreach (var page in pages)
            {
                Assert.That(page.EditingDisabled, Is.True);
                Assert.That(page.Content.Length, Is.LessThanOrEqualTo(page.ContentSize));
            }
            foreach (var note in notes)
                Assert.That(pages.Count(page => page.Content.Contains(note)), Is.EqualTo(1));
        });
    }

    [TestCase(MedicalFormKind.Record)]
    [TestCase(MedicalFormKind.Referral)]
    [TestCase(MedicalFormKind.Prescription)]
    [TestCase(MedicalFormKind.Discharge)]
    public async Task BlankFormsAreEditableAndOmitPatientData(MedicalFormKind kind)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (station, console) = SetupConsole();
            var patient = Register(station);
            var doctor = Staff();
            Assert.That(Ui.TryOpenUi(console, UiKey, doctor), Is.True);
            Assert.That(Medical.TrySelect(console, doctor, patient), Is.True);
            Assert.That(Medical.TryAddNote(console, doctor, patient, FirstNote), Is.True);
            var existing = SEntMan.EntityQuery<PaperComponent>().ToHashSet();
            Assert.That(Medical.TryPrint(console, doctor, null, kind), Is.True);
            var paper = SEntMan.EntityQuery<PaperComponent>().Single(p => !existing.Contains(p));
            Assert.That(paper.EditingDisabled, Is.False);
            Assert.That(paper.Content, Is.Not.Empty);
            Assert.That(paper.Content, Does.Not.Contain(Patient).And.Not.Contain(FirstNote));
        });
    }
}
