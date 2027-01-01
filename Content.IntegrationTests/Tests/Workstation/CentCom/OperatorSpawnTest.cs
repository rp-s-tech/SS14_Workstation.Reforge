#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Maps;
using Content.Server.Shuttles.Components;
using Content.Server.Workstation.CentCom;
using Content.Shared.Spawners.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation.CentCom;

public sealed class OperatorSpawnTest : GameTest
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task DeskBelongsToTheLoadedLayout(bool custom)
    {
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            var loader = Server.System<MapOverrideSystem>();
            var operators = Server.System<OperatorSystem>();
            var path = custom ? WorkstationCentComCVars.MapPath : StationCentcommComponent.DefaultMap;
            maps.CreateMap(out var mapId);
            try
            {
                Assert.That(loader.TryLoadGrid(mapId, path, out var result), Is.True);
                var grid = result!.Value.Owner;
                var markers = SEntMan.AllComponentsList<OperatorSpawnPointComponent>()
                    .Where(x => Server.Transform(x.Uid).GridUid == grid)
                    .ToArray();
                Assert.That(markers, Has.Length.EqualTo(custom ? 2 : 0));
                foreach (var marker in markers)
                    Assert.That(SEntMan.HasComponent<SpawnPointComponent>(marker.Uid), Is.False);

                Assert.That(operators.TryGetSpawnPoint(grid, path, out var spot, out var desk), Is.True);
                Assert.That(spot.EntityId, Is.EqualTo(grid));
                if (custom)
                {
                    Assert.That(desk, Is.Null);
                    Assert.That(markers.Select(x => Server.Transform(x.Uid).Coordinates), Does.Contain(spot));
                    return;
                }

                // A custom map without markers must not inherit the upstream fax offset.
                Assert.That(operators.TryGetSpawnPoint(grid, WorkstationCentComCVars.MapPath, out _, out _), Is.False);
                Assert.That(desk, Is.Not.Null);
                SSpawnAtPosition("WorkstationCentComConsole", desk!.Value);
                Assert.That(operators.TryGetSpawnPoint(grid, path, out var next, out var extra), Is.True);
                Assert.That(next, Is.EqualTo(spot));
                Assert.That(extra, Is.Null);
            }
            finally
            {
                maps.DeleteMap(mapId);
            }
        });
    }
}
