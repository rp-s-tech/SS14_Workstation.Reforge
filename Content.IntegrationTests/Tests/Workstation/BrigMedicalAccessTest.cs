#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.Medical;
using Content.Shared.Access.Systems;
using Content.Shared.Maps;
using Content.Shared.Preferences;
using Content.Shared.Station.Components;
using Content.Shared.Station.Systems;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Systems;
using Content.Shared.Workstation.Medical;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class BrigMedicalAccessTest : GameTest
{
    private EntityUid CreateStation()
    {
        ProtoId<GameMapPrototype> stationMap = "Bagel";
        var map = SProtoMan.Index(stationMap);
        return Server.System<ServerStationSystem>().InitializeNewStation(
            map.Stations["Bagel"], [TestMap!.Grid.Owner], "Workstation", map);
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task BrigmedicRequiresBothWorkplaces(bool security, bool medical)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            if (security)
                SSpawnAtPosition("SpawnPointSecurityOfficer", TestMap!.GridCoords);
            if (medical)
                SSpawnAtPosition("SpawnPointMedicalDoctor", TestMap!.GridCoords);
            SSpawnAtPosition("SpawnPointLawyer", TestMap!.GridCoords);

            var station = CreateStation();
            try
            {
                var jobs = Server.System<ServerStationJobsSystem>().GetJobs(station);
                Assert.That(jobs.ContainsKey("Brigmedic"), Is.EqualTo(security && medical));
                Assert.That(jobs["IAA"], Is.EqualTo(1));
            }
            finally
            {
                SEntMan.DeleteEntity(station);
            }
        });
    }

    [TestCase("ComputerMedicalRecords")]
    [TestCase("ComputerCrewMonitoring")]
    public async Task BrigAccessAloneDoesNotGrantMedicalRecords(string prototype)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var origin = new EntityCoordinates(TestMap!.Grid.Owner, 0.5f, 0.5f);
            var location = new EntityCoordinates(TestMap.Grid.Owner, 1.5f, 0.5f);
            Server.System<SharedMapSystem>().SetTile(TestMap.Grid, location, TestMap.Tile.Tile);
            var station = CreateStation();
            try
            {
                var console = SSpawnAtPosition(prototype, location);
                var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(console);
                Server.System<ServerStationSystem>().SetStation((console, tracker), station);
                SComp<ApcPowerReceiverComponent>(console).Powered = true;
                var patient = Server.System<StationRecordsSystem>()
                    .AddRecordEntry(station, new GeneralStationRecord { Name = "Пациент", Age = 31 });
                Assert.That(patient.IsValid(), Is.True);

                // Use both jobs' actual PDAs. Both cards have Brig, only one has Medical.
                var spawning = Server.System<StationSpawningSystem>();
                var medic = spawning.SpawnPlayerMob(origin, "Brigmedic", new HumanoidCharacterProfile(), station: null);
                var agent = spawning.SpawnPlayerMob(origin, "IAA", new HumanoidCharacterProfile(), station: null);
                var ui = Server.System<SharedUserInterfaceSystem>();
                const MedicalRecordsConsoleKey key = MedicalRecordsConsoleKey.Key;
                var records = Server.System<MedicalRecordsConsoleSystem>();
                Assert.That(ui.TryOpenUi(console, key, agent), Is.False);
                Assert.That(records.TrySelect(console, agent, patient.Id), Is.False);
                Assert.That(ui.TryOpenUi(console, key, medic), Is.True);
                Assert.That(records.TrySelect(console, medic, patient.Id), Is.True);
                Assert.That(records.TryAddNote(console, medic, patient.Id, "Осмотр в бриге"), Is.True);

                // Revoke only Medical on the equipped card while the patient is still selected.
                Assert.That(Server.System<SharedIdCardSystem>().TryFindIdCard(medic, out var card), Is.True);
                Assert.That(Server.System<SharedAccessSystem>()
                    .TrySetTags(card.Owner, ["Security", "Brig", "Maintenance"]), Is.True);
                Assert.That(records.TryPrint(console, medic, patient.Id, MedicalFormKind.Record), Is.False);
                Assert.That(ui.IsUiOpen(console, key, medic), Is.False);
                Assert.That(records.TryAddNote(console, medic, patient.Id, "Повторный осмотр"), Is.False);
                Assert.That(SComp<MedicalRecordsComponent>(station).Notes[patient.Id], Has.Count.EqualTo(1));
            }
            finally
            {
                SEntMan.DeleteEntity(station);
            }
        });
    }
}
