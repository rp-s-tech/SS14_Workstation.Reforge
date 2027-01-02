#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.GameRules;
using Content.IntegrationTests.Utility;
using Content.Server.Workstation.DarkForces;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Prototypes;
using Content.Shared.Verbs;
using Robust.Shared.Localization;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkRoundTest : AntagTest
{
    [TestCase("WorkstationPontific", 3, 1)]
    [TestCase("WorkstationNarsi", 5, 1)]
    [TestCase("WorkstationRatvar", 5, 2)]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GameTickerIgnoredPresets), GameTicker.DummyGameRule)]
    public async Task StartingRoster(string preset, int minimum, int volunteers)
    {
        List<ICommonSession> players = [Client.Session!];
        players.AddRange(await Server.AddDummySessions(minimum - 1));
        await Pair.RunUntilSynced();
        await Server.WaitPost(() => STicker.ToggleReadyAll(true));
        for (var i = 0; i < volunteers; i++)
            await Pair.SetAntagPreference(preset, true, players[i].UserId);

        await Pair.RunUntilSynced();
        await Pair.WaitCommand($"setgamepreset {preset}");
        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();
        await Server.WaitAssertion(() =>
        {
            Assert.That(STicker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            var rule = STicker.GetActiveGameRules<DarkForcesRuleComponent>().Single();
            Assert.That(rule.Comp.Members, Has.Count.EqualTo(volunteers));
            Assert.That(rule.Comp.Quorum, Is.EqualTo(volunteers));
            var verbs = Server.System<SharedVerbSystem>();
            var status = Server.ResolveDependency<ILocalizationManager>().GetString("ws-dark-verb-status");
            var actor = Pair.Player!.AttachedEntity!.Value;
            Assert.That(rule.Comp.Members, Does.Contain(actor));
            Assert.That(verbs.GetLocalVerbs(actor, actor, typeof(Verb)).Any(v => v.Text == status), Is.True);
            var crew = players[^1].AttachedEntity!.Value;
            Assert.That(verbs.GetLocalVerbs(crew, crew, typeof(Verb)).Any(v => v.Text == status), Is.False);
        });

        await Pair.WaitCommand("golobby");
        STicker.SetGamePreset((GamePresetPrototype)null!);
        await Pair.RunUntilSynced();
    }
}
