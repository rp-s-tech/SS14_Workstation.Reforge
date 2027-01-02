#nullable enable
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server.Decals;
using Content.Shared.Decals;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.Workstation;

/// <summary>
/// Server-side cost of transform writes with and without a bounded decal trail.
/// This deliberately excludes tick processing, replication and client rendering.
/// </summary>
public sealed class FootprintBudgetTest : GameTest
{
    private const int Walkers = 16;
    private const int Capacity = 750;
    private const int Leg = 42; // 10.5 m at 0.25 m per move.
    private const int Moves = 4 * Leg; // Two round trips, ending at the starting point.

    [Test]
    public async Task RepeatedCrossingsKeepOnlyTheMostRecentSteps()
    {
        await CreateTestMap();
        var samples = new List<string>();
        await Server.WaitAssertion(() =>
        {
            var grid = TestMap.Grid.Owner;
            var maps = Server.System<SharedMapSystem>();
            var transforms = Server.System<SharedTransformSystem>();
            var decals = Server.System<DecalSystem>();
            var walkers = new EntityUid[Walkers];
            var bounds = new Box2(0, 0, 11, Walkers);

            for (var y = 0; y < Walkers; y++)
            {
                for (var x = 0; x <= 10; x++)
                    maps.SetTile(grid, TestMap.Grid.Comp, new Vector2i(x, y), TestMap.Tile.Tile);

                walkers[y] = SSpawnAtPosition(null, new EntityCoordinates(grid, 0.25f, y + 0.5f));
            }

            // Warm up both paths, then reverse their order to expose timing variation.
            Run(false, false);
            Run(true, false);
            Run(false, true);
            Run(true, true);
            Run(true, true);
            Run(false, true);

            void Run(bool trail, bool report)
            {
                var previous = new Vector2[Walkers];
                for (var i = 0; i < Walkers; i++)
                    previous[i] = Server.Transform(walkers[i]).LocalPosition;

                var live = new Queue<DecalIndex>(Capacity);
                var added = 0;
                var evicted = 0;
                var bytes = GC.GetAllocatedBytesForCurrentThread();
                var start = Stopwatch.GetTimestamp();
                for (var step = 1; step <= Moves; step++)
                {
                    var x = 0.25f + 0.25f * (Leg - Math.Abs(step % (2 * Leg) - Leg));
                    for (var i = 0; i < Walkers; i++)
                    {
                        var position = new Vector2(x, i + 0.5f);
                        transforms.SetLocalPosition(walkers[i], position);
                        if (!trail || Vector2.DistanceSquared(previous[i], position) <= 0.7f * 0.7f)
                            continue;

                        previous[i] = position;
                        if (live.Count == Capacity)
                        {
                            if (!decals.RemoveDecal(grid, live.Dequeue()))
                                Assert.Fail("Lost the oldest footprint.");
                            evicted++;
                        }

                        // Continuously refreshed pigment, seven prints per crossing of a puddle.
                        var color = Color.Red.WithAlpha(1f - 0.15f * (added / Walkers % 7));
                        if (!decals.TryAddDecal("footprint", new EntityCoordinates(grid, position),
                                out var id, color, cleanable: true))
                            Assert.Fail("Could not place a footprint on the test grid.");
                        live.Enqueue(id);
                        added++;
                    }
                }

                var elapsed = Stopwatch.GetElapsedTime(start);
                bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var expected = trail ? Walkers * Moves / 3 : 0;
                Assert.That(added, Is.EqualTo(expected));
                Assert.That(evicted, Is.EqualTo(Math.Max(0, expected - Capacity)));
                Assert.That(decals.GetDecalsIntersecting(grid, bounds).Count, Is.EqualTo(Math.Min(expected, Capacity)));
                if (report)
                    samples.Add($"FootprintBudget trail={trail} walkers={Walkers} moves={Moves * Walkers} " +
                                $"added={added} evicted={evicted} live={live.Count} " +
                                $"elapsed_us={elapsed.TotalMicroseconds:F0} allocated_bytes={bytes}");

                while (live.TryDequeue(out var index))
                {
                    if (!decals.RemoveDecal(grid, index))
                        Assert.Fail("A retained footprint was missing during cleanup.");
                }

                Assert.That(decals.GetDecalsIntersecting(grid, bounds), Is.Empty);
            }
        });

        foreach (var sample in samples)
            TestContext.Out.WriteLine(sample);
    }
}
