#nullable enable
using System.Linq;
using Content.Server.Atmos.Components;
using Content.Server.Workstation.Jobs;
using Content.Server.Workstation.Medical;
using Content.Shared.Body;
using Content.Shared.Buckle;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Systems;
using Content.Shared.Paper;
using Content.Shared.Temperature.Components;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class AutopsyTest : MedicalSpecialistTestBase
{
    private const string Patient = "Алексей Волков";
    private static readonly ProtoId<DamageTypePrototype> Heat = "Heat";
    private const string Examiner = "Ирина Смирнова";
    private const string Pathologist = "WorkstationPathologist";
    private AutopsySystem Autopsy => Server.System<AutopsySystem>();

    private (EntityUid Actor, EntityUid Patient) Prepare(string job = Pathologist)
    {
        Server.CfgMan.SetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled, true);
        var actor = SpawnMedic(job, name: Examiner);
        // Keep exposure on the test grid from interrupting the timed action.
        SEntMan.EnsureComponent<GodmodeComponent>(actor);
        var location = new EntityCoordinates(TestMap!.Grid.Owner, 1.5f, 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, location, TestMap.Tile.Tile);
        var table = SSpawnAtPosition("OperatingTable", location);
        Assert.That(SComp<TransformComponent>(table).Anchored, Is.True);
        var patient = SSpawnAtPosition("MobHuman", location);
        // Prevent vacuum damage without making the patient immune to the procedure.
        SEntMan.RemoveComponent<BarotraumaComponent>(patient);
        SEntMan.RemoveComponent<TemperatureDamageComponent>(patient);
        Server.System<MetaDataSystem>().SetEntityName(patient, Patient);
        Assert.That(Server.System<SharedBuckleSystem>().TryBuckle(patient, actor, table), Is.True);
        return (actor, patient);
    }

    private void KillPatient(EntityUid patient)
    {
        var injury = new DamageSpecifier(SProtoMan.Index(Heat), FixedPoint2.New(230.5));
        Server.System<DamageableSystem>().TryChangeDamage(patient, injury, true);
        Assert.That(Server.System<MobStateSystem>().IsDead(patient), Is.True);
    }

    private Verb? FindVerb(EntityUid actor, EntityUid patient)
    {
        var label = Server.ResolveDependency<ILocalizationManager>().GetString("ws-autopsy-verb");
        return Server.System<SharedVerbSystem>().GetLocalVerbs(patient, actor, typeof(AlternativeVerb))
            .SingleOrDefault(v => v.Text == label);
    }

    private EntityUid[] Organs(EntityUid patient) => Server.System<BodySystem>()
        .EnumerateOrgans<MetaDataComponent>(patient).Select(o => o.Owner).ToArray();

    private DamageSpecifier Injuries(EntityUid patient) => Server.System<DamageableSystem>()
        .GetPositiveDamage((patient, SComp<DamageableComponent>(patient)));

    [Test]
    public async Task ExaminationPrintsOnceAndPreservesBody()
    {
        await CreateTestMap();
        EntityUid actor = default, patient = default;
        EntityUid[] organs = [];
        DamageSpecifier injuries = new();
        PaperComponent[] existing = [];
        await Server.WaitAssertion(() =>
        {
            (actor, patient) = Prepare();
            KillPatient(patient);
            organs = Organs(patient);
            Assert.That(organs, Is.Not.Empty);
            injuries = Injuries(patient);
            existing = SEntMan.EntityQuery<PaperComponent>().ToArray();
            var verb = FindVerb(actor, patient);
            Assert.That(verb, Is.Not.Null);
            verb!.Act!();
            Assert.That(Autopsy.TryStart(actor, patient), Is.False);
            Assert.That(SEntMan.EntityQuery<PaperComponent>(), Is.EquivalentTo(existing));
        });

        await RunSeconds(9);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<MobStateSystem>().IsDead(patient), Is.True);
            Assert.That(Server.System<SharedBuckleSystem>().IsBuckled(patient), Is.True);
            Assert.That(Organs(patient), Is.EquivalentTo(organs));
            Assert.That(Injuries(patient), Is.EqualTo(injuries));
            Assert.That(Autopsy.TryStart(actor, patient), Is.False);
            Assert.That(FindVerb(actor, patient), Is.Null);
            var (report, metadata) = SEntMan.EntityQuery<PaperComponent, MetaDataComponent>()
                .Single(pair => !existing.Contains(pair.Item1));
            Assert.That(report.EditingDisabled, Is.True);
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var title = loc.GetString("ws-autopsy-title");
            Assert.That(metadata.EntityName, Is.EqualTo(loc.GetString("ws-autopsy-item")));
            Assert.That(report.Content, Does.Contain(title).And.Contain(230.5.ToString("0.##", loc.DefaultCulture)));
            var heart = loc.GetString("workstation-organ-heart");
            Assert.That(report.Content, Does.Contain(heart));
            var heat = SProtoMan.Index(Heat).LocalizedName;
            Assert.That(report.Content, Does.Contain(Patient).And.Contain(Examiner).And.Contain(heat).And.Contain("230"));
        });
    }

    [TestCase(Pathologist, false)]
    [TestCase("MedicalDoctor", true)]
    public async Task LivingPatientOrWrongJobIsRejected(string job, bool dead)
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var (actor, patient) = Prepare(job);
            if (dead)
                KillPatient(patient);
            else
                Assert.That(Server.System<MobStateSystem>().IsAlive(patient), Is.True);

            var count = SEntMan.EntityQuery<PaperComponent>().Count();
            Assert.That(FindVerb(actor, patient), Is.Null);
            Assert.That(Autopsy.TryStart(actor, patient), Is.False);
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Count(), Is.EqualTo(count));
        });
    }

    [Test]
    public async Task LosingBadgeBeforeCompletionDoesNotConsumeExamination()
    {
        await CreateTestMap();
        EntityUid actor = default, patient = default;
        EntityUid? badge = null;
        var count = 0;
        await Server.WaitAssertion(() =>
        {
            (actor, patient) = Prepare();
            KillPatient(patient);
            count = SEntMan.EntityQuery<PaperComponent>().Count();
            Assert.That(Autopsy.TryStart(actor, patient), Is.True);
            Assert.That(Server.System<InventorySystem>().TryUnequip(actor, "id", out badge), Is.True);
        });

        await RunSeconds(9);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Count(), Is.EqualTo(count));
            Assert.That(Server.System<InventorySystem>().TryEquip(actor, badge!.Value, "id"), Is.True);
            Assert.That(Autopsy.TryStart(actor, patient), Is.True);
        });

        await RunSeconds(9);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.EntityQuery<PaperComponent>().Count(), Is.EqualTo(count + 1)));
    }
}
