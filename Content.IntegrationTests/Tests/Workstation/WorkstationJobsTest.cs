#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Access.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.Jobs;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Maps;
using Content.Shared.Preferences;
using Content.Shared.Roles.Jobs;
using Content.Shared.Spawners.Components;
using Content.Shared.Station.Systems;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Content.Shared.Workstation.Jobs;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class WorkstationJobsTest : GameTest
{
    private EntityUid CreateStation()
    {
        var map = SProtoMan.Index<GameMapPrototype>("Bagel");
        return Server.System<ServerStationSystem>().InitializeNewStation(
            map.Stations["Bagel"], [TestMap!.Grid.Owner], "Workstation", map);
    }

    [Test]
    public async Task ExtraRolesUseTheirOwnSlotsDepartmentsAndRecords()
    {
        await CreateTestMap();
        await Client.WaitAssertion(() =>
        {
            var jobs = Client.System<SharedJobSystem>();
            foreach (var role in WorkstationJobs.Roles)
            {
                Assert.That(jobs.TryGetPrimaryDepartment(role.Job.Id, out var department), Is.True);
                Assert.That(department!.ID, Is.EqualTo(role.Department.Id));
            }
        });

        await Server.WaitAssertion(() =>
        {
            foreach (var anchor in WorkstationJobs.Roles.Select(role => role.Workplace).Distinct())
                SSpawnAtPosition($"SpawnPoint{anchor.Id}", TestMap!.GridCoords);
            SSpawnAtPosition("SpawnPointLatejoin", TestMap!.GridCoords);

            var cards = new List<EntityUid>();
            var otherStation = SSpawnAtPosition(null, TestMap.GridCoords);
            SEntMan.AddComponent<StationRecordsComponent>(otherStation);
            var otherCard = SSpawnAtPosition("PassengerIDCard", TestMap.GridCoords);
            var otherKey = new StationRecordKey(1, otherStation);
            Server.System<StationRecordKeyStorageSystem>().AssignKey(otherCard, otherKey);

            var station = CreateStation();
            try
            {
                var jobs = Server.System<ServerStationJobsSystem>();
                var departments = Server.System<SharedJobSystem>();
                var minimums = jobs.GetRoundStartJobs(station);
                var available = jobs.GetJobs(station);
                Assert.That(available.ContainsKey("WorkstationCentComOperator"), Is.False);
                Assert.That(WorkstationJobs.Roles, Has.Count.EqualTo(6));

                foreach (var role in WorkstationJobs.Roles)
                {
                    var job = role.Job;
                    Assert.That(minimums[job], Is.Zero, job.Id);
                    Assert.That(available[job], Is.EqualTo(1), job.Id);
                    Assert.That(jobs.GetAvailableJobs(station), Does.Contain(job));
                    Assert.That(departments.TryGetPrimaryDepartment(job.Id, out var department), Is.True);
                    Assert.That(department!.ID, Is.EqualTo(role.Department.Id));

                    var anchorSlots = available[role.Workplace];
                    var user = new NetUserId(Guid.NewGuid());
                    Assert.That(jobs.TryAssignJob(station, job.Id, user), Is.True);
                    Assert.That(jobs.TryAssignJob(station, job.Id, new NetUserId(Guid.NewGuid())), Is.False);
                    Assert.That(jobs.GetAvailableJobs(station), Does.Not.Contain(job));
                    Assert.That(available[role.Workplace], Is.EqualTo(anchorSlots));
                    Assert.That(jobs.TryGetPlayerJobs(station, user, out var assigned), Is.True);
                    Assert.That(assigned, Does.Contain(job));

                    cards.Add(CheckSpawnAndRecord(station, role));
                }
            }
            finally
            {
                SEntMan.DeleteEntity(station);
            }

            // These cards remain alive on the grid after station deletion. Their
            // state must be serializable without resolving the deleted station.
            foreach (var card in cards)
                Assert.That(SComp<StationRecordKeyStorageComponent>(card).Key, Is.Null);
            Assert.That(SComp<StationRecordKeyStorageComponent>(otherCard).Key, Is.EqualTo(otherKey));
        });
    }

    private EntityUid CheckSpawnAndRecord(EntityUid station, WorkstationJob role)
    {
        var markers = SEntMan.AllEntityQueryEnumerator<SpawnPointComponent, TransformComponent>();
        var count = 0;
        while (markers.MoveNext(out var point, out var transform))
        {
            if (point.SpawnType == SpawnPointType.Job && point.Job == role.Job && transform.GridUid == TestMap!.Grid.Owner)
                count++;
        }
        Assert.That(count, Is.EqualTo(1), role.Job.Id);

        var profile = new HumanoidCharacterProfile();
        var mob = Server.System<StationSpawningSystem>().SpawnPlayerCharacterOnStation(station, role.Job, profile);
        Assert.That(mob, Is.Not.Null, role.Job.Id);
        Assert.That(Server.System<SharedIdCardSystem>().TryFindIdCard(mob!.Value, out var card), Is.True, role.Job.Id);
        Assert.That(card.Comp.JobDepartments, Does.Contain(role.Department), role.Job.Id);
        Assert.That(SComp<PresetIdCardComponent>(card.Owner).JobName, Is.EqualTo(role.Job), role.Job.Id);
        Assert.That(SComp<AccessComponent>(card.Owner).Tags, Is.SupersetOf(SProtoMan.Index(role.Job).Access), role.Job.Id);

        var records = Server.System<StationRecordsSystem>();
        records.CreateGeneralRecord((station, SComp<StationRecordsComponent>(station)), card.Owner,
            role.Job.Id, profile.Age, profile.Species, profile.Gender, role.Job.Id, null, null, profile);
        var key = SComp<StationRecordKeyStorageComponent>(card.Owner).Key;
        Assert.That(key, Is.Not.Null);
        Assert.That(records.TryGetRecord<GeneralStationRecord>(key!.Value, out var record), Is.True);
        Assert.That(record!.JobPrototype, Is.EqualTo(role.Job.Id));
        return card.Owner;
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task SlotsRequireEnabledWorkplacesOnThisStation(bool enabled)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var cfg = Server.ResolveDependency<IConfigurationManager>();
            var previous = cfg.GetCVar(WorkstationJobCVars.Enabled);
            cfg.SetCVar(WorkstationJobCVars.Enabled, enabled);
            try
            {
                SSpawnAtPosition("SpawnPointSecurityOfficer", TestMap!.GridCoords);
                SSpawnAtPosition("SpawnPointAnyJob", TestMap.GridCoords);
                var station = CreateStation();
                try
                {
                    var jobs = Server.System<ServerStationJobsSystem>().GetJobs(station);
                    Assert.That(jobs.ContainsKey("SeniorOfficer"), Is.EqualTo(enabled));
                    Assert.That(jobs.ContainsKey("SecurityOfficer"), Is.True);
                    Assert.That(jobs.ContainsKey("SeniorPhysician"), Is.False);
                    Assert.That(jobs.ContainsKey("Brigmedic"), Is.False);
                    Assert.That(jobs.ContainsKey("IAA"), Is.False);
                }
                finally
                {
                    SEntMan.DeleteEntity(station);
                }
            }
            finally
            {
                cfg.SetCVar(WorkstationJobCVars.Enabled, previous);
            }
        });
    }
}
