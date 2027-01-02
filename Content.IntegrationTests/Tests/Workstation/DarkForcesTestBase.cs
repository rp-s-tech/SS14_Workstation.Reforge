#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Server.Workstation.DarkForces;
using Content.Shared.Maps;
using Content.Shared.Mind;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public abstract class DarkForcesTestBase : GameTest
{
    private readonly List<EntityUid> _rules = [];
    private EntityUid? _station;
    protected DarkForcesSystem Dark => Server.System<DarkForcesSystem>();

    // The test map supplies the grid and the station supplies the ownership checks.
    // Start just the rule. Preset startup and player selection are tested separately.
    protected EntityUid StartDark(DarkForcesMode mode)
    {
        if (_station == null)
        {
            SSpawnAtPosition("SpawnPointLatejoin", TestMap!.GridCoords);
            ProtoId<GameMapPrototype> mapId = "Bagel";
            var map = SProtoMan.Index(mapId);
            _station = Server.System<ServerStationSystem>().InitializeNewStation(
                map.Stations["Bagel"], [TestMap.Grid.Owner], "Workstation", map);
        }

        EntProtoId prototype = $"Workstation{mode}Rule";
        var ticker = Server.System<ServerGameTicker>();
        Assert.That(ticker.StartGameRule(prototype, out var rule), Is.True);
        var id = rule!.Value.Owner;
        _rules.Add(id);
        Assert.That(SComp<DarkForcesRuleComponent>(id).Mode, Is.EqualTo(mode));
        return id;
    }

    protected EntityUid Person(bool join = false)
    {
        var actor = SSpawnAtPosition("MobHuman", TestMap!.GridCoords);
        var minds = Server.System<SharedMindSystem>();
        var mind = minds.CreateMind(null);
        minds.TransferTo(mind, actor, mind: mind);
        if (join)
            Assert.That(Dark.Enlist(_rules[^1], actor), Is.True);
        return actor;
    }

    protected EntityUid Deploy(EntityUid actor)
    {
        Assert.That(Dark.Complete(actor, actor, DarkRite.Deploy), Is.True);
        var rule = SComp<DarkForcesRuleComponent>(SComp<DarkForcesMemberComponent>(actor).Rule);
        Assert.That(rule.Altar, Is.Not.Null);
        return rule.Altar!.Value;
    }

    public override async Task DoTeardown()
    {
        try
        {
            if (_station is not { } station)
                return;

            await Server.WaitPost(() =>
            {
                var ticker = Server.System<ServerGameTicker>();
                foreach (var id in _rules)
                {
                    if (SEntMan.Deleted(id))
                        continue;

                    if (ticker.IsGameRuleActive(id))
                        ticker.EndGameRule(id);
                    SEntMan.DeleteEntity(id);
                }

                if (!SEntMan.Deleted(station))
                    SEntMan.DeleteEntity(station);
            });
        }
        finally
        {
            await base.DoTeardown();
        }
    }
}
