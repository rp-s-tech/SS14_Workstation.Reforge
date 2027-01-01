#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Players.PlayTimeTracking;
using Content.Shared.Roles;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class MentorJobsTest : GameTest
{
    [TestCase("SeniorEngineer", "JobChiefEngineer", 12, "Engineering")]
    [TestCase("SeniorPhysician", "JobChiefMedicalOfficer", 12, "Medical")]
    [TestCase("SeniorResearcher", "JobResearchDirector", 12, "Research")]
    [TestCase("SeniorOfficer", "JobWarden", 6, "Security")]
    [RunOnSide(Side.Server)]
    public void MentorQualificationsAndEquipment(string id, string prerequisite, int hours, string access)
    {
        var job = SProtoMan.Index<JobPrototype>(id);
        var times = SProtoMan.EnumeratePrototypes<PlayTimeTrackerPrototype>()
            .ToDictionary(p => p.ID, _ => TimeSpan.FromHours(70));

        // Total and department hours must not substitute for experience in the required job.
        times[prerequisite] = TimeSpan.FromHours(hours) - TimeSpan.FromSeconds(1);
        Assert.That(JobRequirements.TryRequirementsMet(job, times, out _, SEntMan, SProtoMan, null), Is.False);
        times[prerequisite] = TimeSpan.FromHours(hours);
        Assert.That(JobRequirements.TryRequirementsMet(job, times, out _, SEntMan, SProtoMan, null), Is.True);

        Assert.That(job.PlayTimeTracker.Id, Is.EqualTo("Job" + id));
        Assert.That(job.Access.Select(a => a.Id), Does.Contain(access));
        Assert.That(job.Access.Select(a => a.Id), Does.Not.Contain("Command"));
        Assert.That(job.StartingGear, Is.Not.Null);
        IEquipmentLoadout gear = SProtoMan.Index(job.StartingGear!.Value);
        Assert.That(gear.GetGear("id"), Is.EqualTo("Workstation" + id + "PDA"));
    }
}
