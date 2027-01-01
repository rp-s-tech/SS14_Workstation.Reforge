#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Access.Components;
using Content.Shared.Antag;
using Content.Shared.Inventory;
using Content.Shared.Mindshield;
using Content.Shared.PDA;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class StaffJobsTest : GameTest
{
    [TestCase("Brigmedic", "Medical", 4, 3)]
    [TestCase("IAA", "Command", 10, 10)]
    public async Task StaffSpawnAndQualifications(string jobId, string department, int hours, int securityHours)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var job = SProtoMan.Index<JobPrototype>(jobId);
            var requirements = Server.System<SharedRoleSystem>().GetRoleRequirements(job);
            Assert.That(requirements, Has.Count.EqualTo(2));
            var times = requirements!.OfType<DepartmentTimeRequirement>()
                .ToDictionary(req => req.Department.Id, req => req.Time.TotalHours);
            Assert.That(times[department], Is.EqualTo(hours));
            Assert.That(times["Security"], Is.EqualTo(securityHours));

            var actor = Server.System<StationSpawningSystem>().SpawnPlayerMob(
                TestMap!.GridCoords, jobId, new HumanoidCharacterProfile(), station: null);
            var inventory = Server.System<InventorySystem>();
            foreach (var slot in new[] { "jumpsuit", "back", "ears", "shoes" })
                Assert.That(inventory.TryGetSlotEntity(actor, slot, out _), Is.True, slot);

            Assert.That(inventory.TryGetSlotEntity(actor, "id", out var pda), Is.True);
            var card = SComp<PdaComponent>(pda!.Value).ContainedId;
            Assert.That(card, Is.Not.Null);
            var id = SComp<IdCardComponent>(card!.Value);
            Assert.That(id.LocalizedJobTitle, Is.EqualTo(job.LocalizedName));
            Assert.That(id.JobIcon, Is.EqualTo(job.Icon));
            Assert.That(id.JobDepartments.Select(dep => dep.Id), Does.Contain(jobId == "Brigmedic" ? "Security" : "Service"));

            var allowed = jobId == "Brigmedic"
                ? new[] { "Security", "Medical", "Brig", "Maintenance" }
                : new[] { "Service", "Lawyer", "Brig", "Maintenance" };
            Assert.That(SComp<AccessComponent>(card.Value).Tags.Select(tag => tag.Id), Is.EquivalentTo(allowed));

            Server.System<MindShieldSystem>().GetMindshieldStatus(actor, out var shielded, out _);
            Assert.That(shielded, Is.True);
        });
    }

    [Test]
    public async Task MindshieldRestrictedAntagsExcludeStaff()
    {
        await Server.WaitAssertion(() =>
        {
            var restricted = SProtoMan.EnumeratePrototypes<AntagSpecifierPrototype>()
                .Where(spec => spec.JobBlacklist is { } jobs &&
                               jobs.Contains("SecurityOfficer") && jobs.Contains("HeadOfPersonnel"))
                .ToArray();
            Assert.That(restricted.Select(spec => spec.ID), Does.Contain("Traitor"));
            foreach (var spec in restricted)
            {
                foreach (var job in new[] { "Brigmedic", "IAA", "SeniorOfficer", "SeniorEngineer", "SeniorPhysician", "SeniorResearcher" })
                    Assert.That(spec.JobBlacklist!.Contains(job), Is.True, $"{job} eligible for {spec.ID}");
            }
        });
    }
}
