using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Workstation.Economy;
using Content.Shared.Roles;
using Content.Shared.Workstation.Jobs;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class WorkstationSalariesTest : GameTest
{
    [Test]
    [RunOnSide(Side.Server)]
    public void StandardRatesCoverCrewAndUseJobIds()
    {
        var salaries = SProtoMan.Index<WorkstationSalariesPrototype>(WorkstationSalariesPrototype.Standard);
        var jobs = SProtoMan.EnumeratePrototypes<DepartmentPrototype>()
            // StationJobsTest injects a synthetic department with jobs such as TCaptain.
            .Where(department => !department.EditorHidden && department.ID != "StationJobsTestDepartment")
            .SelectMany(department => department.Roles)
            .Distinct();

        foreach (var job in jobs)
            Assert.That(salaries.Rates.ContainsKey(job), Is.True, job.Id);

        foreach (var role in WorkstationJobs.Roles)
            Assert.That(salaries.GetRate(role.Job.Id), Is.Positive, role.Job.Id);

        Assert.That(salaries.Rates.Values, Is.All.GreaterThanOrEqualTo(0));
        Assert.That(salaries.GetRate("Captain"), Is.EqualTo(3000));
        Assert.That(salaries.GetRate("WorkstationSurgeon"), Is.EqualTo(1500));
        Assert.That(salaries.GetRate("WorkstationPathologist"), Is.EqualTo(1000));
        Assert.That(salaries.GetRate("Passenger"), Is.Zero);
        Assert.That(salaries.GetRate("ERTLeader"), Is.Zero);
        Assert.That(salaries.GetRate("job-name-captain"), Is.Zero);
        Assert.That(salaries.GetRate(null), Is.Zero);
    }

    [Test]
    [RunOnSide(Side.Server)]
    public void NegativeRateCannotDebitAccount()
    {
        var salaries = new WorkstationSalariesPrototype { Rates = { ["Captain"] = -1 } };
        Assert.That(salaries.GetRate("Captain"), Is.Zero);
    }
}
