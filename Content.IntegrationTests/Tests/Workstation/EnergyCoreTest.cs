#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Server.Workstation.EnergyCore;
using Content.Shared.Atmos;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.NodeContainer;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Workstation.EnergyCore;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class EnergyCoreTest : GameTest
{
    [TestPrototypes]
    private const string LoadPrototype = """
        - type: entity
          id: WorkstationTestCoreLoad
          components:
          - type: Transform
            anchored: true
          - type: NodeContainer
            nodes:
              input:
                !type:CableDeviceNode
                nodeGroupID: HVPower
          - type: PowerConsumer
            drawRate: 250
        """;

    private readonly record struct Rig(EntityUid Console, EntityUid Core, EntityUid Pipe, EntityUid Cable, EntityUid Load);

    private WorkstationEnergyCoreSystem Cores => Server.System<WorkstationEnergyCoreSystem>();
    private SharedPowerReceiverSystem Receivers => Server.System<SharedPowerReceiverSystem>();

    private EntityCoordinates Tile(int x, int y = 0)
    {
        var position = new EntityCoordinates(TestMap!.Grid.Owner, x + 0.5f, y + 0.5f);
        Server.System<SharedMapSystem>().SetTile(TestMap.Grid, position, TestMap.Tile.Tile);
        return position;
    }

    private void Link(EntityUid console, EntityUid core)
    {
        Server.System<DeviceLinkSystem>().SaveLinks(null, console, core,
            [new("WorkstationEnergyCoreOutput", "WorkstationEnergyCoreInput")]);
    }

    private Rig Install(int x)
    {
        var position = Tile(x);
        var cable = SSpawnAtPosition("CableHV", position);
        var core = SSpawnAtPosition("WorkstationEnergyCore", position);
        var pipe = SSpawnAtPosition("GasPipeStraight", Tile(x, -1));
        var console = SSpawnAtPosition("WorkstationEnergyCoreConsole", Tile(x, 1));
        Receivers.SetNeedsPower(console, false);
        Link(console, core);
        var loadPosition = Tile(x + 1);
        SSpawnAtPosition("CableHV", loadPosition);
        var load = SSpawnAtPosition("WorkstationTestCoreLoad", loadPosition);
        return new Rig(console, core, pipe, cable, load);
    }

    private GasMixture Fuel(EntityUid pipe) => ((PipeNode) SComp<NodeContainerComponent>(pipe).Nodes["pipe"]).Air;

    private void Start(Rig rig)
    {
        var state = Cores.GetState(rig.Console);
        Assert.That(state.Core, Is.EqualTo(SEntMan.GetNetEntity(rig.Core)));
        Assert.That(state.Status, Is.EqualTo(EnergyCoreStatus.Ready));
        Assert.That(Cores.TrySetRunning(rig.Console, rig.Core, true), Is.True);
    }

    private void CheckOutput(Rig rig, bool running)
    {
        var supply = SComp<PowerSupplierComponent>(rig.Core);
        var load = SComp<PowerConsumerComponent>(rig.Load);
        Assert.That(supply.Enabled, Is.EqualTo(running));
        Assert.That(load.ReceivedPower, Is.EqualTo(running ? load.DrawRate : 0f).Within(0.1f));
        if (!running)
            return;

        var state = Cores.GetState(rig.Console);
        Assert.That(state.Status, Is.EqualTo(EnergyCoreStatus.Running));
        Assert.That(state.Core, Is.EqualTo(SEntMan.GetNetEntity(rig.Core)));
        Assert.That(state.FuelMoles, Is.EqualTo(Fuel(rig.Pipe).GetMoles(Gas.Frezon)).Within(0.001f));
        Assert.That(state.OutputWatts, Is.EqualTo(supply.MaxSupply).And.Positive);
    }

    [Test]
    public async Task PowerLossRestartAndRemovalAreLocalToOneController()
    {
        await CreateTestMap();
        Rig first = default, second = default;
        await Server.WaitAssertion(() =>
        {
            first = Install(0);
            // Both rigs share a grid but have separate power and gas networks.
            Tile(2);
            second = Install(3);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Fuel(first.Pipe).SetMoles(Gas.Frezon, 30f);
            Fuel(second.Pipe).SetMoles(Gas.Frezon, 60f);
            Assert.That(Cores.TrySetRunning(first.Console, second.Core, true), Is.False);
            Start(first);
            Start(second);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(first, true);
            CheckOutput(second, true);
            Assert.That(Cores.TrySetRunning(first.Console, second.Core, false), Is.False);
            Receivers.SetPowerDisabled(first.Console, true);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Cores.GetState(first.Console).Status, Is.EqualTo(EnergyCoreStatus.NoPower));
            Assert.That(Cores.TrySetRunning(first.Console, first.Core, true), Is.False);
            CheckOutput(first, false);
            CheckOutput(second, true);
            Receivers.SetPowerDisabled(first.Console, false);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(first, false);
            Start(first);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(first, true);
            SDeleteNow(first.Core);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Cores.GetState(first.Console).Status, Is.EqualTo(EnergyCoreStatus.NoLink));
            Assert.That(SComp<PowerConsumerComponent>(first.Load).ReceivedPower, Is.Zero);
            SDeleteNow(first.Console);
            CheckOutput(second, true);
            Assert.That(Cores.TrySetRunning(second.Console, second.Core, false), Is.True);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() => CheckOutput(second, false));
    }

    [Test]
    public async Task LastFuelPortionPipeAndCableLossRequireManualRestart()
    {
        await CreateTestMap();
        Rig rig = default;
        await Server.WaitAssertion(() => rig = Install(0));
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Cores.GetState(rig.Console).Status, Is.EqualTo(EnergyCoreStatus.NoFuel));
            Assert.That(Cores.TrySetRunning(rig.Console, rig.Core, true), Is.False);
            Fuel(rig.Pipe).SetMoles(Gas.Frezon, SComp<WorkstationEnergyCoreComponent>(rig.Core).MolesPerSecond);
            Start(rig);
            Assert.That(Fuel(rig.Pipe).GetMoles(Gas.Frezon), Is.Zero);
            Assert.That(Cores.GetState(rig.Console).Status, Is.EqualTo(EnergyCoreStatus.Running));
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(rig, false);
            Fuel(rig.Pipe).SetMoles(Gas.Frezon, 30f);
            Start(rig);
            SDeleteNow(rig.Pipe);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(rig, false);
            Assert.That(Cores.GetState(rig.Console).Status, Is.EqualTo(EnergyCoreStatus.NoPipe));
            Assert.That(Cores.TrySetRunning(rig.Console, rig.Core, true), Is.False);
            rig = rig with { Pipe = SSpawnAtPosition("GasPipeStraight", Tile(0, -1)) };
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Fuel(rig.Pipe).SetMoles(Gas.Frezon, 30f);
            Start(rig);
            SDeleteNow(rig.Cable);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Cores.GetState(rig.Console).Status, Is.EqualTo(EnergyCoreStatus.NoCable));
            Assert.That(Cores.TrySetRunning(rig.Console, rig.Core, true), Is.False);
            CheckOutput(rig, false);
        });
    }

    [Test]
    public async Task AddingASecondControllerStopsGenerationUntilTheLinkIsUnique()
    {
        await CreateTestMap();
        Rig rig = default;
        EntityUid extra = default;
        await Server.WaitAssertion(() =>
        {
            rig = Install(0);
            extra = SSpawnAtPosition("WorkstationEnergyCoreConsole", Tile(-1));
            Receivers.SetNeedsPower(extra, false);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Fuel(rig.Pipe).SetMoles(Gas.Frezon, 30f);
            Start(rig);
            Link(extra, rig.Core);
        });
        await RunSeconds(2);
        await Server.WaitAssertion(() =>
        {
            CheckOutput(rig, false);
            foreach (var console in new[] { rig.Console, extra })
            {
                Assert.That(Cores.GetState(console).Status, Is.EqualTo(EnergyCoreStatus.AmbiguousLink));
                Assert.That(Cores.TrySetRunning(console, rig.Core, true), Is.False);
            }
            SDeleteNow(extra);
        });
        await RunSeconds(1);
        await Server.WaitAssertion(() => Start(rig));
    }
}
