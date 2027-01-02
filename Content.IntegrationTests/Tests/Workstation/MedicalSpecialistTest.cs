#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Station.Systems;
using Content.Server.Workstation.Jobs;
using Content.Server.Workstation.Medical;
using Content.Server.Workstation.Surgery;
using Content.Shared.Access.Components;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mind;
using Content.Shared.PDA;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Content.Shared.Storage;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests.Workstation;

public abstract class MedicalSpecialistTestBase : GameTest
{
    protected void WithSpecialists(bool enabled, Action check)
    {
        var config = Server.ResolveDependency<IConfigurationManager>();
        var flag = WorkstationJobCVars.MedicalSpecialistsEnabled;
        var previous = config.GetCVar(flag);
        try
        {
            config.SetCVar(flag, enabled);
            check();
        }
        finally
        {
            config.SetCVar(flag, previous);
        }
    }

    protected EntityUid SpawnMedic(string job, string? mindJob = null, string name = "John Doe")
    {
        var actor = Server.System<StationSpawningSystem>().SpawnPlayerMob(
            new EntityCoordinates(TestMap!.Grid.Owner, 0.5f, 0.5f),
            job,
            new HumanoidCharacterProfile { Name = name },
            station: null);
        var minds = Server.System<SharedMindSystem>();
        var mind = minds.CreateMind(null);
        minds.TransferTo(mind, actor, mind: mind);
        Server.System<SharedRoleSystem>().MindAddJobRole(mind.Owner, silent: true, jobPrototype: mindJob ?? job);
        return actor;
    }
}

public sealed class MedicalSpecialistTest : MedicalSpecialistTestBase
{
    private const string Surgeon = "WorkstationSurgeon";
    private const string Pathologist = "WorkstationPathologist";

    [Test]
    public async Task OperatingTableDescriptionFollowsSettingsAndRespectsCustomText()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() => WithSpecialists(false, () =>
        {
            var config = Server.CfgMan;
            var surgery = config.GetCVar(SurgeryCVars.Enabled);
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var autopsyText = loc.GetString("workstation-autopsy-table-description");
            var surgeryText = loc.GetString("workstation-surgery-table-description");
            var metadata = Server.System<MetaDataSystem>();
            var table = SSpawnAtPosition("OperatingTable", TestMap!.GridCoords);
            var meta = SEntMan.GetComponent<MetaDataComponent>(table);
            var original = meta.EntityPrototype!.Description;
            Assert.That(meta.EntityDescription, Is.EqualTo(original));
            try
            {
                config.SetCVar(SurgeryCVars.Enabled, true);
                Assert.That(meta.EntityDescription, Is.EqualTo(original));
                config.SetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled, true);
                Assert.That(meta.EntityDescription, Is.EqualTo(surgeryText));
                config.SetCVar(SurgeryCVars.Enabled, false);
                Assert.That(meta.EntityDescription, Is.EqualTo(autopsyText));
                var placed = SSpawnAtPosition("OperatingTable", TestMap.GridCoords);
                var custom = SEntMan.GetComponent<MetaDataComponent>(placed);
                Assert.That(custom.EntityDescription, Is.EqualTo(autopsyText));
                metadata.SetEntityDescription(placed, "Custom table");
                config.SetCVar(SurgeryCVars.Enabled, true);
                Assert.That(meta.EntityDescription, Is.EqualTo(surgeryText));
                config.SetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled, false);
                Assert.That(meta.EntityDescription, Is.EqualTo(original));
                Assert.That(custom.EntityDescription, Is.EqualTo("Custom table"));
            }
            finally
            {
                config.SetCVar(SurgeryCVars.Enabled, surgery);
            }
        }));
    }

    [TestCase(false, true, true, false)]
    [TestCase(true, false, true, false)]
    [TestCase(true, true, false, false)]
    [TestCase(true, true, true, true)]
    public async Task OptionalSlotsRequireMedicalWorkplace(bool enabled, bool marker, bool table, bool expected)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() => WithSpecialists(enabled, () =>
        {
            var grid = TestMap!.GridCoords;
            if (marker)
                SSpawnAtPosition("SpawnPointMedicalDoctor", grid);
            if (table)
                SSpawnAtPosition("OperatingTable", grid);
            SSpawnAtPosition("SpawnPointLatejoin", grid);

            Robust.Shared.Prototypes.ProtoId<GameMapPrototype> mapId = "Bagel";
            var map = SProtoMan.Index(mapId);
            var station = Server.System<ServerStationSystem>().InitializeNewStation(
                map.Stations["Bagel"], [TestMap.Grid.Owner], "Workstation", map);
            try
            {
                var jobs = Server.System<ServerStationJobsSystem>();
                var slots = jobs.GetJobs(station);
                var doctors = slots["MedicalDoctor"];
                foreach (var job in new[] { Surgeon, Pathologist })
                {
                    Assert.That(slots.ContainsKey(job), Is.EqualTo(expected), job);
                    if (!expected)
                        continue;

                    Assert.That(jobs.GetRoundStartJobs(station)[job], Is.Zero, job);
                    Assert.That(slots[job], Is.EqualTo(1), job);
                    Assert.That(jobs.TryAssignJob(station, job, new NetUserId(Guid.NewGuid())), Is.True, job);
                    Assert.That(jobs.TryAssignJob(station, job, new NetUserId(Guid.NewGuid())), Is.False, job);
                    Assert.That(slots["MedicalDoctor"], Is.EqualTo(doctors));
                }
            }
            finally
            {
                SEntMan.DeleteEntity(station);
            }
        }));
    }

    [TestCase(Surgeon, "JobWorkstationPathologist", "WorkstationSurgery")]
    [TestCase(Pathologist, "JobMedicalDoctor", "WorkstationAutopsy")]
    public async Task QualificationsAndIssuedKit(string job, string prerequisite, string access)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() => WithSpecialists(true, () =>
        {
            var prototype = SProtoMan.Index<JobPrototype>(job);
            var requirements = Server.System<SharedRoleSystem>().GetRoleRequirements(prototype);
            var experience = requirements!.OfType<RoleTimeRequirement>().Single();
            Assert.That(experience.Role.Id, Is.EqualTo(prerequisite));
            Assert.That(experience.Time, Is.EqualTo(TimeSpan.FromHours(4)));

            var actor = SpawnMedic(job);
            var inventory = Server.System<InventorySystem>();
            foreach (var slot in new[] { "jumpsuit", "ears", "shoes", "gloves", "belt", "pocket1" })
                Assert.That(inventory.TryGetSlotEntity(actor, slot, out _), Is.True, slot);

            Assert.That(inventory.TryGetSlotEntity(actor, "id", out var pda), Is.True);
            Assert.That(SComp<MetaDataComponent>(pda!.Value).EntityPrototype?.ID, Is.EqualTo(job + "PDA"));
            var card = SComp<PdaComponent>(pda.Value).ContainedId;
            Assert.That(card, Is.Not.Null);
            Assert.That(SComp<MetaDataComponent>(card!.Value).EntityPrototype?.ID, Is.EqualTo(job + "IDCard"));
            var id = SComp<IdCardComponent>(card.Value);
            Assert.That(id.LocalizedJobTitle, Is.EqualTo(prototype.LocalizedName));
            Assert.That(id.JobDepartments.Select(dep => dep.Id), Does.Contain("Medical"));
            Assert.That(SComp<AccessComponent>(card.Value).Tags.Select(tag => tag.Id),
                Is.EquivalentTo(new[] { "Medical", access }));

            Assert.That(inventory.TryGetSlotEntity(actor, "back", out var bag), Is.True);
            var items = SComp<StorageComponent>(bag!.Value).StoredItems.Keys
                .Select(item => SComp<MetaDataComponent>(item).EntityPrototype?.ID);
            var tools = job == Surgeon
                ? new[] { "Scalpel", "Retractor", "Hemostat", "Cautery" }
                : new[] { "BoxFolderClipboardThreePapers", "BodyBagFolded", "Scalpel" };
            Assert.That(items, Is.SupersetOf(tools));
        }));
    }

    [TestCase(Surgeon, true, false)]
    [TestCase(Pathologist, false, true)]
    [TestCase("MedicalDoctor", false, false)]
    [TestCase("ChiefMedicalOfficer", true, true)]
    public async Task ProceduresRequireMatchingJobAndWornCard(string job, bool surgery, bool autopsy)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() => WithSpecialists(true, () =>
        {
            var access = Server.System<MedicalSpecialistAccessSystem>();
            var actor = SpawnMedic(job);
            Assert.That(access.CanDiagnose(actor), Is.True);
            Assert.That(access.CanOperate(actor), Is.EqualTo(surgery));
            Assert.That(access.CanPerformAutopsy(actor), Is.EqualTo(autopsy));

            WithSpecialists(false, () =>
            {
                Assert.That(access.CanDiagnose(actor), Is.False);
                Assert.That(access.CanOperate(actor), Is.False);
                Assert.That(access.CanPerformAutopsy(actor), Is.False);
            });
            Assert.That(access.CanDiagnose(actor), Is.True);

            Assert.That(Server.System<InventorySystem>().TryUnequip(actor, "id"), Is.True);
            Assert.That(access.CanDiagnose(actor), Is.False);
            Assert.That(access.CanOperate(actor), Is.False);
            Assert.That(access.CanPerformAutopsy(actor), Is.False);

            // The card still has the right name and access tags, but the wearer has a different job.
            var impostor = SpawnMedic(job, "Passenger");
            Assert.That(access.CanDiagnose(impostor), Is.False);
            Assert.That(access.CanOperate(impostor), Is.False);
            Assert.That(access.CanPerformAutopsy(impostor), Is.False);
        }));
    }
}
