#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Atmos.Consoles;
using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Power.EntitySystems;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.Shared.Timing;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class AtmosMonitorReplicationTest : GameTest
{
    private const AtmosMonitoringConsoleUiKey Key = AtmosMonitoringConsoleUiKey.Key;

    public override PoolSettings PoolSettings => new() { Connected = true, Dirty = true };

    [Test]
    public async Task BothOperatorsSeeNetworkChangesAndOneCanReconnect()
    {
        var map = await CreateTestMap();
        // Use the pooled client's regular content, serializers and test prototypes, but connect
        // it to the same server as the first player. The spare server has no players.
        await using var spare = await PoolManager.GetServerClient(new PoolSettings { Destructive = true });
        var observer = spare.Client;
        var net = observer.ResolveDependency<IClientNetManager>();
        var ui = Server.System<SharedUserInterfaceSystem>();
        var location = new EntityCoordinates(map.Grid.Owner, 0.5f, 0.5f);
        EntityUid console = default, first = default, second = default, sensor = default;
        NetEntity monitor = default;

        async Task Tick(int count = 10)
        {
            for (var i = 0; i < count; i++)
            {
                await Pair.RunTicksSync(1);
                await observer.WaitRunTicks(1);
            }
        }

        async Task ConnectObserver()
        {
            await Task.WhenAll(observer.WaitIdleAsync(), Server.WaitIdleAsync());
            observer.SetConnectTarget(Server);
            await observer.WaitPost(() => net.ClientConnect(null!, 0, "AtmosObserver"));
            await Tick();
            Assert.That(Server.PlayerMan.Sessions.Length, Is.EqualTo(2));
        }

        async Task DisconnectObserver()
        {
            await Server.WaitPost(() => ui.CloseUi(console, Key, second));
            await Tick();
            await observer.WaitPost(() => net.ClientDisconnect("Reconnect the second operator"));
            await Tick();
            Assert.That(Server.PlayerMan.Sessions.Length, Is.EqualTo(1));
        }

        void AttachObserver()
        {
            var session = Server.PlayerMan.Sessions.Single(s => s.Name == "AtmosObserver");
            Server.PlayerMan.SetAttachedEntity(session, second);
        }

        void Refresh()
        {
            Server.System<AtmosMonitoringConsoleSystem>()
                .UpdateUIState(console, SComp<AtmosMonitoringConsoleComponent>(console), SComp<TransformComponent>(console));
        }

        void Power(EntityUid uid)
        {
            Server.System<SharedPowerReceiverSystem>().SetNeedsPower(uid, false);
            SComp<ApcPowerReceiverComponent>(uid).Powered = true;
        }

        async Task CheckReadings(bool hasSensor, params RobustIntegrationTest.ClientIntegrationInstance[] clients)
        {
            await Server.WaitAssertion(Refresh);
            await Tick();
            AtmosMonitoringConsoleComponent serverState = null!;
            AtmosMonitoringConsoleBoundInterfaceState? readings = null;
            var expected = hasSensor ? 1 : 0;
            await Server.WaitAssertion(() =>
            {
                serverState = SComp<AtmosMonitoringConsoleComponent>(console);
                Assert.That(serverState.AtmosDevices, Has.Count.EqualTo(expected));
                Assert.That(serverState.AtmosPipeChunks, Has.Count.EqualTo(hasSensor ? 2 : 1));
                Assert.That(ui.TryGetUiState(console, Key, out readings), Is.True);
                Assert.That(readings!.AtmosNetworks, Has.Length.EqualTo(expected));
            });
            foreach (var client in clients)
            {
                await client.WaitAssertion(() =>
                {
                    var entities = client.EntMan;
                    var uid = entities.GetEntity(monitor);
                    var clientUi = client.System<SharedUserInterfaceSystem>();
                    Assert.That(clientUi.IsUiOpen(uid, Key, client.Session!.AttachedEntity!.Value), Is.True);
                    Assert.That(clientUi.TryGetUiState<AtmosMonitoringConsoleBoundInterfaceState>(uid, Key, out var state), Is.True);
                    Assert.That(state!.AtmosNetworks, Has.Length.EqualTo(expected));
                    if (hasSensor)
                    {
                        var entry = state.AtmosNetworks.Single();
                        var source = readings!.AtmosNetworks.Single();
                        Assert.That(entry.NetEntity, Is.EqualTo(source.NetEntity));
                        Assert.That(entry.NetId, Is.EqualTo(source.NetId));
                        Assert.That(entry.PressureData, Is.Positive.And.EqualTo(source.PressureData));
                        Assert.That(entry.IsPowered, Is.True);
                    }

                    var component = entities.GetComponent<AtmosMonitoringConsoleComponent>(uid);
                    Assert.That(component.AtmosDevices.Keys, Is.EquivalentTo(serverState.AtmosDevices.Keys));
                    Assert.That(component.AtmosPipeChunks.Keys, Is.EquivalentTo(serverState.AtmosPipeChunks.Keys));
                    foreach (var (origin, chunk) in serverState.AtmosPipeChunks)
                        Assert.That(component.AtmosPipeChunks[origin].AtmosPipeData, Is.EqualTo(chunk.AtmosPipeData));
                });
            }
        }

        await ConnectObserver();
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            SEntMan.EnsureComponent<GridAtmosphereComponent>(map.Grid.Owner);
            for (var y = 1; y <= 4; y++)
                maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(0, y), map.Tile.Tile);

            first = SSpawnAtPosition("InteractionTestMob", location);
            second = SSpawnAtPosition("InteractionTestMob", location);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, first);
            AttachObserver();
            console = SSpawnAtPosition("ComputerAtmosMonitoring", new EntityCoordinates(map.Grid.Owner, 0.5f, 1.5f));
            monitor = SEntMan.GetNetEntity(console);
            Power(console);
            var activatable = SComp<ActivatableUIComponent>(console);
            Assert.That(Server.System<ActivatableUISystem>().RequiresExclusiveUser((console, activatable)), Is.False);
            SSpawnAtPosition("GasPipeStraight", new EntityCoordinates(map.Grid.Owner, 0.5f, 3.5f));
        });
        await Tick();
        await Server.WaitAssertion(() =>
        {
            Assert.That(ui.TryOpenUi(console, Key, first), Is.True);
            Assert.That(ui.TryOpenUi(console, Key, second), Is.True);
        });
        await CheckReadings(false, Client, observer);

        // A sensor on the far side of the four-tile chunk boundary adds a new chunk.
        await Server.WaitPost(() =>
        {
            sensor = SSpawnAtPosition("GasPipeSensor", new EntityCoordinates(map.Grid.Owner, 0.5f, 4.5f));
            Power(sensor);
        });
        await Tick();
        await Server.WaitAssertion(() =>
        {
            var nodes = Server.System<NodeContainerSystem>();
            Assert.That(nodes.TryGetNode<PipeNode>(sensor, "monitored", out var pipe), Is.True);
            pipe!.Air.Temperature = 293.15f;
            pipe.Air.SetMoles(Gas.Oxygen, 10);
        });
        await CheckReadings(true, Client, observer);
        await DisconnectObserver();
        await Server.WaitPost(() => SEntMan.DeleteEntity(sensor));
        await Tick();
        await CheckReadings(false, Client);
        await ConnectObserver();
        await Server.WaitPost(AttachObserver);
        await Tick();
        await Server.WaitAssertion(() => Assert.That(ui.TryOpenUi(console, Key, second), Is.True));
        await CheckReadings(false, Client, observer);
        await DisconnectObserver();
        await spare.CleanReturnAsync();
    }

    [Test]
    public async Task FullSnapshotIsNotConsumedAndDeltaAddsNewChunksWithoutChangingBaseline()
    {
        var origin = new Vector2i(0, 0);
        var added = new Vector2i(1, 0);
        var subnet = new AtmosMonitoringConsoleSubnet(7, AtmosPipeLayer.Primary, Color.Blue);
        IComponentState original = null!, reconstructed = null!;
        await Server.WaitAssertion(() =>
        {
            var uid = SSpawn(null);
            var monitor = SEntMan.AddComponent<AtmosMonitoringConsoleComponent>(uid);
            var tick = SGameTiming.CurTick + 1;
#pragma warning disable RA0002 // Build synthetic network states at precise ticks, without a live pipe grid.
            monitor.AtmosPipeChunks[origin] = new AtmosPipeChunk(origin) { AtmosPipeData = { [subnet] = 1 } };
            monitor.ForceFullUpdateTick = tick;
            IComponentState Snapshot(GameTick from) =>
                SEntMan.GetComponentState(SEntMan.EventBus, monitor, ServerSession, from)!;

            original = Snapshot(tick);
            Assert.That(original, Is.Not.InstanceOf<IComponentDeltaState>());
            Assert.That(Snapshot(tick), Is.Not.InstanceOf<IComponentDeltaState>());
            monitor.AtmosPipeChunks[origin].AtmosPipeData[subnet] = 2;
            monitor.AtmosPipeChunks[origin] = monitor.AtmosPipeChunks[origin] with { LastUpdate = tick + 1 };
            monitor.AtmosPipeChunks[added] = new AtmosPipeChunk(added)
            {
                LastUpdate = tick + 1,
                AtmosPipeData = { [subnet] = 4 },
            };
#pragma warning restore RA0002
            var delta = Snapshot(tick + 1);
            Assert.That(delta, Is.InstanceOf<IComponentDeltaState>());
            reconstructed = ((IComponentDeltaState) delta).CreateNewFullState(original);
        });

        await Client.WaitAssertion(() =>
        {
            var uid = CSpawn(null);
            var monitor = CEntMan.AddComponent<AtmosMonitoringConsoleComponent>(uid);
            var apply = new ComponentHandleState(original, null);
            CEntMan.EventBus.RaiseComponentEvent(uid, monitor, ref apply);
            Assert.That(monitor.AtmosPipeChunks, Has.Count.EqualTo(1));
            Assert.That(monitor.AtmosPipeChunks[origin].AtmosPipeData[subnet], Is.EqualTo(1ul));
            apply = new ComponentHandleState(reconstructed, null);
            CEntMan.EventBus.RaiseComponentEvent(uid, monitor, ref apply);
            Assert.That(monitor.AtmosPipeChunks[origin].AtmosPipeData[subnet], Is.EqualTo(2ul));
            Assert.That(monitor.AtmosPipeChunks[added].AtmosPipeData[subnet], Is.EqualTo(4ul));
        });
    }
}
