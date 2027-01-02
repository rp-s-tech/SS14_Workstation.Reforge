#nullable enable
using System.Numerics;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Emp;
using Content.Server.Power.Components;
using Content.Server.Silicons.StationAi;
using Content.Server.Station.Systems;
using Content.Server.SurveillanceCamera;
using Content.Shared.DeviceNetwork;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.DeviceNetwork.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Silicons.StationAi;
using Content.Shared.Station.Components;
using Content.Shared.StationAi;
using Content.Shared.SurveillanceCamera;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using ClientAi = Content.Client.Silicons.StationAi.StationAiSystem;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class StationAiNavigationTest : InteractionTest
{
    protected override string PlayerPrototype => "StationAiBrain";

    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestNavigationStation
          name: Atlas
          parent: BaseStation
        """;

    private EntityUid SpawnPowered(string prototype, float x)
    {
        var device = SSpawnAtPosition(prototype, new EntityCoordinates(MapData.Grid.Owner, x, 0.5f));
        Server.System<SharedPowerReceiverSystem>().SetNeedsPower(device, false);
        SComp<ApcPowerReceiverComponent>(device).Powered = true;
        return device;
    }

    private async Task<(EntityUid Core, EntityUid Camera, EntityUid Station)> SetupNavigation()
    {
        var client = Client.System<ClientAi>();
        var stations = Server.System<ServerStationSystem>();
        var grid = MapData.Grid.Owner;
        EntityUid core = default, camera = default, station = default;

        await Client.WaitAssertion(() => Assert.That(client.CanNavigateTo(MapData.CGridUid), Is.False));
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            for (var x = 1; x <= 11; x++)
                maps.SetTile(grid, MapData.Grid.Comp, new Vector2i(x, 0), MapData.Tile.Tile);

            station = SSpawn("TestNavigationStation");
            stations.AddGridToStation(station, grid);
            core = SpawnPowered("PlayerStationAiEmpty", 0.5f);
            camera = SpawnPowered("SurveillanceCameraGeneral", 1.5f);
            Server.System<SurveillanceCameraSystem>().SetActive(camera, true);
            var containers = Server.System<SharedContainerSystem>();
            Assert.That(containers.Insert(SPlayer, containers.GetContainer(core, StationAiCoreComponent.Container)), Is.True);
        });
        await RunUntilSynced();
        return (core, camera, station);
    }

    [Test]
    public async Task JumpRequiresControlAndLiveCameraCoverage()
    {
        var (core, camera, station) = await SetupNavigation();
        var client = Client.System<ClientAi>();
        var ai = Server.System<StationAiSystem>();
        var stations = Server.System<ServerStationSystem>();
        var cameras = Server.System<SurveillanceCameraSystem>();
        var network = Server.System<DeviceNetworkSystem>();
        var grid = MapData.Grid.Owner;
        var target = new Vector2(2.5f, 0.5f);
        await Client.WaitAssertion(() =>
        {
            Assert.That(client.CanNavigateTo(MapData.CGridUid), Is.True);
            Assert.That(client.CanNavigateTo(CPlayer), Is.False);
            client.RequestNavigation(MapData.CGridUid, target);
            // A second click in the same tick must not bypass the server's query limit.
            client.RequestNavigation(MapData.CGridUid, new Vector2(3.5f, 0.5f));
        });
        await RunTicksSync(8);

        await Server.WaitAssertion(() =>
        {
            var component = SComp<StationAiCoreComponent>(core);
            var eye = component.RemoteEntity!.Value;
            Assert.That(Server.Transform(eye).Coordinates, Is.EqualTo(new EntityCoordinates(grid, target)));
            Assert.That(Server.Transform(SPlayer).ParentUid, Is.EqualTo(core));

            var next = new Vector2(3.5f, 0.5f);
            Assert.That(ai.TryNavigate(core, grid, next), Is.False);
            Assert.That(ai.TryNavigate(SPlayer, MapData.MapUid, next), Is.False);
            Assert.That(ai.TryNavigate(SPlayer, grid, new Vector2(float.NaN, 0)), Is.False);
            Assert.That(ai.TryNavigate(SPlayer, grid, new Vector2(11.5f, 0.5f)), Is.False);
            Assert.That(ai.TryNavigate(SPlayer, grid, new Vector2(24, 0)), Is.False);

            var wall = SSpawnAtPosition("WallSolid", new EntityCoordinates(grid, new Vector2(4.5f, 0.5f)));
            Assert.That(ai.TryNavigate(SPlayer, grid, new Vector2(5.5f, 0.5f)), Is.False);
            SEntMan.DeleteEntity(wall);

            var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(camera);
            var other = SSpawn("TestNavigationStation");
            var maps = Server.System<SharedMapSystem>();
            var foreign = maps.CreateGridEntity(MapData.MapId);
            Server.System<SharedTransformSystem>().SetWorldPosition(foreign, new Vector2(32, 0));
            maps.SetTile(foreign.Owner, foreign.Comp, new Vector2i(3, 0), MapData.Tile.Tile);
            stations.AddGridToStation(other, foreign.Owner);
            Assert.That(ai.TryNavigate(SPlayer, foreign.Owner, next), Is.False);
            stations.SetStation((camera, tracker), other);
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
            stations.SetStation((camera, tracker), station);

            var operatorTracker = SEntMan.EnsureComponent<StationTrackerComponent>(SPlayer);
            stations.SetStation((SPlayer, operatorTracker), other);
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
            stations.SetStation((SPlayer, operatorTracker), station);

            var eyes = Server.System<SharedEyeSystem>();
            eyes.SetTarget(SPlayer, null);
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
            eyes.SetTarget(SPlayer, eye);
            foreach (var device in new[] { SPlayer, camera })
            {
                Assert.That(network.DisconnectDevice(device), Is.True);
                Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
                Assert.That(network.ConnectDevice(device), Is.True);
            }
            cameras.SetActive(camera, false);
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
            cameras.SetActive(camera, true);
            ai.SetVisionEnabled((camera, SComp<StationAiVisionComponent>(camera)), false);
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
            ai.SetVisionEnabled((camera, SComp<StationAiVisionComponent>(camera)), true);
            foreach (var device in new[] { core, camera })
            {
                SComp<ApcPowerReceiverComponent>(device).Powered = false;
                Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.False);
                SComp<ApcPowerReceiverComponent>(device).Powered = true;
            }

            Assert.That(Server.Transform(eye).Coordinates, Is.EqualTo(new EntityCoordinates(grid, target)));
            Assert.That(ai.TryNavigate(SPlayer, grid, next), Is.True);
            ai.SwitchRemoteEntityMode((core, component), false);
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.False);
        });
        await RunUntilSynced();
        await Client.WaitAssertion(() => Assert.That(client.CanNavigateTo(MapData.CGridUid), Is.False));
    }

    [Test]
    public async Task RetuningEitherCameraChannelBreaksNavigationUntilRestored()
    {
        var (_, camera, _) = await SetupNavigation();
        await Server.WaitAssertion(() =>
        {
            var network = Server.System<DeviceNetworkSystem>();
            var device = SComp<DeviceNetworkComponent>(camera);
            var ai = Server.System<StationAiSystem>();
            var grid = MapData.Grid.Owner;
            var target = new Vector2(2.5f, 0.5f);
            var input = device.ReceiveFrequency;
            var output = device.TransmitFrequency;

            network.SetReceiveFrequency(camera, new DeviceFrequency(1));
            Assert.That(network.IsDeviceConnected(camera), Is.True);
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.False);
            network.SetReceiveFrequency(camera, input);
            network.SetTransmitFrequency(camera, new DeviceFrequency(2));
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.False);
            network.SetTransmitFrequency(camera, output);
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.True);
        });
    }

    [Test]
    public async Task ConstructedCameraRequiresAConfiguredNetwork()
    {
        var (_, camera, _) = await SetupNavigation();
        await Server.WaitAssertion(() =>
        {
            SEntMan.DeleteEntity(camera);
            var replacement = SpawnPowered("SurveillanceCameraConstructed", 4.5f);
            Server.System<SurveillanceCameraSystem>().SetActive(replacement, true);
            var ai = Server.System<StationAiSystem>();
            var grid = MapData.Grid.Owner;
            var target = new Vector2(2.5f, 0.5f);
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.False);
            var configure = new SurveillanceCameraSetupSetNetwork(0)
            {
                Actor = SPlayer,
                UiKey = SurveillanceCameraSetupUiKey.Camera,
            };
            SEntMan.EventBus.RaiseLocalEvent(replacement, (object) configure, true);
            Assert.That(ai.TryNavigate(SPlayer, grid, target), Is.True);
        });
    }

    [Test]
    public async Task ClientJumpUsesSurvivingCameraAndRechecksCoverageAfterDeletion()
    {
        var (core, camera, _) = await SetupNavigation();
        var client = Client.System<ClientAi>();
        EntityUid second = default, eye = default;
        var target = new Vector2(2.5f, 0.5f);
        var next = new Vector2(3.5f, 0.5f);
        await Server.WaitAssertion(() =>
        {
            eye = SComp<StationAiCoreComponent>(core).RemoteEntity!.Value;
            second = SpawnPowered("SurveillanceCameraSecurity", 4.5f);
            Server.System<SurveillanceCameraSystem>().SetActive(second, true);
            Assert.That(Server.System<EmpSystem>().TryEmpEffects(camera, 0, TimeSpan.FromSeconds(5)), Is.True);
        });
        await Client.WaitAssertion(() => client.RequestNavigation(MapData.CGridUid, target));
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(eye).Coordinates, Is.EqualTo(new EntityCoordinates(MapData.Grid.Owner, target)));
            SEntMan.DeleteEntity(second);
        });
        await Client.WaitAssertion(() => client.RequestNavigation(MapData.CGridUid, next));
        await RunSeconds(1);
        await Server.WaitAssertion(() =>
            Assert.That(Server.Transform(eye).Coordinates, Is.EqualTo(new EntityCoordinates(MapData.Grid.Owner, target))));

        await RunSeconds(4);
        await Client.WaitAssertion(() => client.RequestNavigation(MapData.CGridUid, next));
        await RunTicksSync(8);
        await Server.WaitAssertion(() =>
            Assert.That(Server.Transform(eye).Coordinates, Is.EqualTo(new EntityCoordinates(MapData.Grid.Owner, next))));
    }
}
