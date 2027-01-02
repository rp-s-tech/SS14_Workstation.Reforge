#nullable enable
using System.Linq;
using Content.Server.Workstation.Diagnostics;
using Content.Server.Workstation.Surgery;
using Content.Shared.Body;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Verbs;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class OrganAssessmentTest : MedicalSpecialistTestBase
{
    private OrganAssessmentSystem Assessment => Server.System<OrganAssessmentSystem>();
    private SharedContainerSystem Containers => Server.System<SharedContainerSystem>();

    private EntityUid RemoveOrgan(EntityUid patient, string category)
    {
        var body = Containers.GetContainer(patient, BodyComponent.ContainerID);
        var organ = body.ContainedEntities.Single(uid => SComp<OrganComponent>(uid).Category?.Id == category);
        Assert.That(Containers.Remove(organ, body), Is.True);
        return organ;
    }

    [Test]
    public async Task NaturalSpeciesDifferencesDoNotCountAsOrganLoss()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var patient = SSpawnAtPosition("MobSlimePerson", TestMap!.GridCoords);
            var slime = Assessment.Assess(patient);
            Assert.That(slime.Species, Is.EqualTo("SlimePerson"));
            Assert.That(slime.CanOperate, Is.True);
            Assert.That(slime.Present, Does.Contain("Brain").And.Not.Contain("Heart"));
            Assert.That(slime.Missing, Is.Empty);
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var report = Server.System<OrganDiagnosticsSystem>().FormatReport(patient, slime);
            Assert.That(report, Does.Contain(loc.GetString("workstation-organ-slime-core")));
            Assert.That(report, Does.Contain(loc.GetString("workstation-diagnostics-complete")));
            Assert.That(report, Does.Not.Contain(loc.GetString("workstation-organ-heart")));

            var skeleton = Assessment.Assess(SSpawnAtPosition("MobSkeletonPerson", TestMap.GridCoords));
            Assert.That(skeleton.Supported, Is.False);
            Assert.That(skeleton.CanOperate, Is.False);
            Assert.That(skeleton.Missing, Is.Empty);

            var item = Assessment.Assess(SSpawnAtPosition("HandheldHealthAnalyzer", TestMap.GridCoords));
            Assert.That(item.Supported, Is.False);
            Assert.That(item.CanOperate, Is.False);
            Assert.That(item.Present, Is.Empty);
            Assert.That(item.Missing, Is.Empty);
        });
    }

    [TestCase("Heart", false)]
    [TestCase("Lungs", false)]
    [TestCase("Appendix", true)]
    public async Task AssessmentTracksRemovalAndReinsertion(string category, bool canOperate)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var patient = SSpawnAtPosition("MobHuman", TestMap!.GridCoords);
            var initial = Assessment.Assess(patient);
            Assert.That(initial.Species, Is.EqualTo("Human"));
            Assert.That(initial.CanOperate, Is.True);
            Assert.That(initial.Present, Does.Contain(category));
            Assert.That(initial.Missing, Is.Empty);

            var organ = RemoveOrgan(patient, category);
            var injured = Assessment.Assess(patient);
            Assert.That(injured.Supported, Is.True);
            Assert.That(injured.CanOperate, Is.EqualTo(canOperate));
            Assert.That(injured.Present, Does.Not.Contain(category));
            Assert.That(injured.Missing, Is.EqualTo(new[] { category }));

            Assert.That(Containers.Insert(organ, Containers.GetContainer(patient, BodyComponent.ContainerID)), Is.True);
            var restored = Assessment.Assess(patient);
            Assert.That(restored.CanOperate, Is.True);
            Assert.That(restored.Present, Is.EquivalentTo(initial.Present));
            Assert.That(restored.Missing, Is.Empty);
        });
    }

    [Test]
    public async Task DoctorCanDiagnoseMissingHeartWithScannerAndCurrentCredentials()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() => WithSpecialists(true, () =>
        {
            var doctor = SpawnMedic("MedicalDoctor");
            var patient = SSpawnAtPosition("MobHuman", TestMap!.GridCoords);
            var diagnostics = Server.System<OrganDiagnosticsSystem>();
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var label = loc.GetString("workstation-diagnostics-verb");
            bool HasDiagnosisVerb() => Server.System<SharedVerbSystem>()
                .GetLocalVerbs(patient, doctor, typeof(UtilityVerb)).Any(verb => verb.Text == label);

            Assert.That(diagnostics.TryDiagnose(doctor, patient), Is.False);
            var scanner = SSpawnAtPosition("HandheldHealthAnalyzer", TestMap.GridCoords);
            Assert.That(Server.System<SharedHandsSystem>().TryPickup(doctor, scanner), Is.True);
            Assert.That(HasDiagnosisVerb(), Is.True);
            Assert.That(diagnostics.TryDiagnose(doctor, patient), Is.True);
            Assert.That(diagnostics.TryDiagnose(doctor, scanner), Is.False);

            RemoveOrgan(patient, "Heart");
            Assert.That(diagnostics.TryDiagnose(doctor, patient), Is.True);
            var report = diagnostics.FormatReport(patient, Assessment.Assess(patient));
            var lines = report.Split('\n');
            Assert.That(lines, Has.Length.EqualTo(3));
            var heart = loc.GetString("workstation-organ-heart");
            Assert.That(lines[1], Does.Contain(heart));
            Assert.That(lines[2], Does.Not.Contain(heart));

            Assert.That(Server.System<InventorySystem>().TryUnequip(doctor, "id", out _), Is.True);
            Assert.That(HasDiagnosisVerb(), Is.False);
            Assert.That(diagnostics.TryDiagnose(doctor, patient), Is.False);
        }));
    }
}
