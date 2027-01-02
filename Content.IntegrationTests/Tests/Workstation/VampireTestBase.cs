#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.Server.GameTicking;
using Content.Server.Workstation.Vampire;
using Content.Shared.Mind;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public abstract class VampireTestBase : GameTest
{
    private readonly List<EntityUid> _rules = [];
    protected EntityUid Rule;
    protected VampireSystem Vamp => Server.System<VampireSystem>();

    // The full preset test covers selection. Here the test controls who joins each rule.
    protected EntityUid StartVampire()
    {
        EntProtoId prototype = "WorkstationVampireRule";
        var ticker = Server.System<ServerGameTicker>();
        Assert.That(ticker.StartGameRule(prototype, out var rule), Is.True);
        Rule = rule!.Value.Owner;
        _rules.Add(Rule);
        return Person(true);
    }

    protected EntityUid Person(bool join = false)
    {
        var actor = SSpawnAtPosition("MobHuman", TestMap!.GridCoords);
        var minds = Server.System<SharedMindSystem>();
        var mind = minds.CreateMind(null);
        minds.TransferTo(mind, actor, mind: mind);
        if (join)
            Assert.That(Vamp.Enlist(Rule, actor), Is.True);
        return actor;
    }

    public override async Task DoTeardown()
    {
        try
        {
            // Game rules live outside TestMap and must not leak into the next pooled test.
            if (_rules.Count == 0)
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
            });
        }
        finally
        {
            await base.DoTeardown();
        }
    }
}
