using Content.Client.Atmos.Components;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Atmos;
using Content.Shared.Storage;
using Robust.Client.GameObjects;
using Robust.Client.Timing;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Networking;

public sealed class ClientEntityArrivalTest : GameTest
{
    [Test]
    public async Task ShelfWaitsForReplicatedItemPositions()
    {
        await Client.WaitAssertion(() =>
        {
            var entities = Client.ResolveDependency<IEntityManager>();
            var timing = Client.ResolveDependency<IClientGameTiming>();
            var containers = entities.System<SharedContainerSystem>();
            var shelf = entities.CreateEntityUninitialized("ShelfKitchen");
            var item = entities.CreateEntityUninitialized("Crowbar");
            try
            {
                entities.InitializeAndStartEntity(shelf, doMapInit: true);
                entities.InitializeAndStartEntity(item, doMapInit: true);
                var storage = entities.GetComponent<StorageComponent>(shelf);
                // Membership arrives first. The server hasn't supplied the layout yet.
                using (timing.StartStateApplicationArea())
                {
                    Assert.That(containers.Insert(item, storage.Container, force: true), Is.True);
                }

                Assert.That(storage.Container.Contains(item), Is.True);
                Assert.That(storage.StoredItems.ContainsKey(item), Is.False);

                // A PVS detach/reattach need not include a new storage state.
                var location = new ItemStorageLocation { Position = new(3, 0) };
                storage.StoredItems[item] = location;
                using (timing.StartStateApplicationArea())
                {
                    Assert.That(containers.Remove(item, storage.Container, reparent: false, force: true), Is.True);
                    Assert.That(containers.Insert(item, storage.Container, force: true), Is.True);
                }

                Assert.That(storage.StoredItems[item], Is.EqualTo(location));
            }
            finally
            {
                entities.DeleteEntity(item);
                entities.DeleteEntity(shelf);
            }
        });
    }

    [Test]
    public async Task AlreadyBurningCandleCreatesLightAfterInit()
    {
        await Client.WaitAssertion(() =>
        {
            var entities = Client.ResolveDependency<IEntityManager>();
            var appearance = entities.System<AppearanceSystem>();
            var candle = entities.CreateEntityUninitialized("Candle");
            try
            {
                appearance.SetData(candle, FireVisuals.OnFire, true);
                entities.InitializeAndStartEntity(candle, doMapInit: true);
                var fire = entities.GetComponent<FireVisualsComponent>(candle);
                appearance.FrameUpdate(0);
                Assert.That(fire.LightEntity, Is.Not.Null);
                var light = fire.LightEntity!.Value;
                Assert.That(entities.HasComponent<PointLightComponent>(light), Is.True);
                Assert.That(entities.GetComponent<TransformComponent>(light).ParentUid, Is.EqualTo(candle));

                appearance.SetData(candle, FireVisuals.OnFire, false);
                appearance.FrameUpdate(0);
                Assert.That(fire.LightEntity, Is.Null);
                Assert.That(entities.EntityExists(light), Is.False);
            }
            finally
            {
                entities.DeleteEntity(candle);
            }
        });
    }
}
