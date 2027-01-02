#nullable enable
using System.Linq;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Workstation.Jobs;
using Content.Server.Workstation.Surgery;
using Content.Shared.Access.Systems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Roles;
using Content.Shared.Verbs;
using Content.Shared.Workstation.Surgery;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Workstation;

public abstract class SurgeryTestBase : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";
    private bool _previousJobs;
    private bool _previousSurgery;

    protected async Task PreparePatient()
    {
        await Server.WaitPost(() =>
        {
            _previousJobs = Server.CfgMan.GetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled);
            _previousSurgery = Server.CfgMan.GetCVar(SurgeryCVars.Enabled);
            Server.CfgMan.SetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled, true);
            Server.CfgMan.SetCVar(SurgeryCVars.Enabled, true);
        });

        await AddAtmosphere();
        await SpawnTarget("MobHuman");
        var table = ToServer(await Spawn("OperatingTable"));
        await Server.WaitPost(() =>
        {
            var minds = Server.System<SharedMindSystem>();
            var mind = minds.CreateMind(ServerSession!.UserId, Comp<MetaDataComponent>(Player).EntityName);
            minds.TransferTo(mind, SPlayer, mind: mind);
            Server.System<SharedRoleSystem>().MindAddJobRole(mind.Owner, silent: true, jobPrototype: "WorkstationSurgeon");

            var inventory = Server.System<InventorySystem>();
            var coords = SEntMan.GetCoordinates(PlayerCoords);
            var uniform = SEntMan.SpawnAtPosition("ClothingUniformJumpsuitColorGrey", coords);
            var card = SEntMan.SpawnAtPosition("WorkstationSurgeonIDCard", coords);
            Server.System<SharedIdCardSystem>().TryChangeFullName(card, Comp<MetaDataComponent>(Player).EntityName);
            Assert.That(inventory.TryEquip(SPlayer, uniform, "jumpsuit"), Is.True);
            Assert.That(inventory.TryEquip(SPlayer, card, "id"), Is.True);
            Assert.That(Server.System<SharedBuckleSystem>().TryBuckle(STarget!.Value, null, table), Is.True);
        });
        await RunTicks(3);
    }

    protected override async Task TearDown()
    {
        await Server.WaitPost(() =>
        {
            Server.CfgMan.SetCVar(SurgeryCVars.Enabled, _previousSurgery);
            Server.CfgMan.SetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled, _previousJobs);
        });
        await base.TearDown();
    }
}

public sealed class SurgeryTest : SurgeryTestBase
{
    private async Task StartBleeding()
    {
        await Server.WaitPost(() =>
            Assert.That(Server.System<BloodstreamSystem>()
                .TryModifyBleedAmount((STarget!.Value, Comp<BloodstreamComponent>()), 6f), Is.True));
    }

    private Verb? FindStep(string step)
    {
        var label = Server.ResolveDependency<ILocalizationManager>().GetString($"workstation-surgery-verb-{step}");
        return Server.System<SharedVerbSystem>().GetLocalVerbs(STarget!.Value, SPlayer, typeof(Verb))
            .SingleOrDefault(v => v.Text == label);
    }

    private async Task StartStep(string step)
    {
        await Server.WaitPost(() =>
        {
            var verb = FindStep(step);
            Assert.That(verb, Is.Not.Null, step);
            verb!.Act!();
        });
        await RunTicks(1);
        Assert.That(ActiveDoAfters.Count(), Is.EqualTo(1), step);
        Assert.That(ActiveDoAfters.Single().Args.Event, Is.TypeOf<SurgeryDoAfterEvent>());
    }

    [TestCase("ScalpelAdvanced")]
    [TestCase("ScalpelLaser")]
    public async Task SurgicalScalpelsCanInciseButShivsCannot(string tool)
    {
        await PreparePatient();
        await StartBleeding();
        await PlaceInHands("ScalpelShiv");
        await Server.WaitPost(() => Assert.That(FindStep("incise"), Is.Null));
        await PlaceInHands(tool);
        await StartStep("incise");
        await AwaitDoAfters();
        await PlaceInHands("Retractor");
        await Server.WaitPost(() => Assert.That(FindStep("retract"), Is.Not.Null));
    }

    [Test]
    public async Task BleedingRequiresIncisionAndRetractionBeforeHemostasis()
    {
        await PreparePatient();
        await PlaceInHands("Scalpel");
        await Server.WaitPost(() => Assert.That(FindStep("incise"), Is.Null));
        await StartBleeding();
        await PlaceInHands("Retractor");
        await Server.WaitPost(() => Assert.That(FindStep("retract"), Is.Null));

        await PlaceInHands("Scalpel");
        await StartStep("incise");
        await AwaitDoAfters();
        await PlaceInHands("Hemostat");
        await Server.WaitPost(() => Assert.That(FindStep("stop-bleeding"), Is.Null));

        await PlaceInHands("Retractor");
        await StartStep("retract");
        await AwaitDoAfters();
        await PlaceInHands("Hemostat");
        await StartStep("stop-bleeding");
        Assert.That(Comp<BloodstreamComponent>().BleedAmount, Is.Positive);
        await AwaitDoAfters();
        Assert.That(Comp<BloodstreamComponent>().BleedAmount, Is.Zero);
        await Server.WaitPost(() => Assert.That(FindStep("stop-bleeding"), Is.Null));

        await PlaceInHands("Cautery");
        await StartStep("close");
        await AwaitDoAfters();
        await Server.WaitPost(() => Assert.That(FindStep("close"), Is.Null));
    }

    [Test]
    public async Task CancellationAndToolReplacementPreventIncision()
    {
        await PreparePatient();
        await StartBleeding();
        await PlaceInHands("Scalpel");
        await StartStep("incise");
        await CancelDoAfters();

        Verb? stale = null;
        await Server.WaitPost(() => { stale = FindStep("incise"); });
        await StartStep("incise");
        var pending = ActiveDoAfters.Single();
        await Drop();
        await PlaceInHands("Scalpel");
        await RunTicks(3);
        Assert.That(pending.Cancelled, Is.True);
        await Server.WaitPost(() =>
        {
            Assert.That(FindStep("incise"), Is.Not.Null);
            stale!.Act!();
            Assert.That(ActiveDoAfters, Is.Empty, "A menu action from the original scalpel must not use its replacement.");
        });
    }

    [Test]
    public async Task LosingBadgeInterruptsOperationAndBlocksRestart()
    {
        await PreparePatient();
        await StartBleeding();
        await PlaceInHands("Scalpel");
        await StartStep("incise");
        var pending = ActiveDoAfters.Single();
        await Server.WaitPost(() =>
            Assert.That(Server.System<InventorySystem>().TryUnequip(SPlayer, "id", out _), Is.True));
        await RunTicks(3);
        Assert.That(pending.Cancelled, Is.True);
        await Server.WaitPost(() => Assert.That(FindStep("incise"), Is.Null));
    }

    [Test]
    public async Task DisablingSurgeryCancelsRetractionAndClearsIncision()
    {
        await PreparePatient();
        await StartBleeding();
        await PlaceInHands("Scalpel");
        await StartStep("incise");
        await AwaitDoAfters();
        await PlaceInHands("Retractor");
        await StartStep("retract");
        var pending = ActiveDoAfters.Single();
        await Server.WaitPost(() => Server.CfgMan.SetCVar(SurgeryCVars.Enabled, false));
        await RunTicks(3);
        Assert.That(pending.Cancelled, Is.True);
        await PlaceInHands("Scalpel");
        await Server.WaitPost(() =>
        {
            Assert.That(FindStep("incise"), Is.Null);
            Server.CfgMan.SetCVar(SurgeryCVars.Enabled, true);
            Assert.That(FindStep("incise"), Is.Not.Null);
        });
        Assert.That(Comp<BloodstreamComponent>().BleedAmount, Is.Positive);
    }
}
