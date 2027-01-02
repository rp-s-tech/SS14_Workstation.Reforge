#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.GameRules;
using Content.IntegrationTests.Utility;
using Content.Server.Roles;
using Content.Server.Workstation.Vampire;
using Content.Shared.Antag;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Prototypes;
using Content.Shared.Verbs;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class VampireRoundTest : AntagTest
{
    [Test]
    [EnsureCVar(Side.Server, typeof(CCVars), nameof(CCVars.GameTickerIgnoredPresets), GameTicker.DummyGameRule)]
    public async Task OnlyVolunteerReceivesVampireRoleAndStatusVerb()
    {
        const string preset = "WorkstationVampire";
        ProtoId<AntagSpecifierPrototype> specifier = preset;
        var crew = await Server.AddDummySessions(4);
        await Pair.RunUntilSynced();
        await Server.WaitPost(() => STicker.ToggleReadyAll(true));
        await Pair.SetAntagPreference(preset, true);
        foreach (var session in crew)
            await Pair.SetAntagPreference(preset, false, session.UserId);

        await Pair.RunUntilSynced();
        await Pair.WaitCommand($"setgamepreset {preset}");
        await Pair.WaitCommand("startround");
        await Pair.RunUntilSynced();
        await Server.WaitAssertion(() =>
        {
            Assert.That(STicker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            Assert.That(STicker.PlayerGameStatuses, Has.Count.EqualTo(5));
            Assert.That(STicker.PlayerGameStatuses.Values.All(s => s == PlayerGameStatus.JoinedGame));

            var rule = STicker.GetActiveGameRules<VampireRuleComponent>().Single();
            var actor = Pair.Player!.AttachedEntity!.Value;
            Assert.That(rule.Comp.Vampire, Is.EqualTo(actor));
            SAssertAntagInitialized(SProtoMan.Index(specifier), Client.Session!);
            Assert.That(SEntMan.HasComponent<VampireComponent>(actor), Is.True);
            var briefing = Server.System<RoleSystem>().MindGetBriefing(SComp<VampireComponent>(actor).Mind);
            Assert.That(briefing, Does.Contain("0/100").And.Contain("0/3"));

            var verbs = Server.System<SharedVerbSystem>();
            var status = Server.ResolveDependency<ILocalizationManager>().GetString("ws-vampire-verb-status");
            Assert.That(verbs.GetLocalVerbs(actor, actor, typeof(Verb)).Any(v => v.Text == status), Is.True);
            foreach (var session in crew)
            {
                var member = session.AttachedEntity!.Value;
                Assert.That(SEntMan.HasComponent<VampireComponent>(member), Is.False);
                Assert.That(verbs.GetLocalVerbs(member, member, typeof(Verb)).Any(v => v.Text == status), Is.False);
            }
        });

        await Pair.WaitCommand("golobby");
        STicker.SetGamePreset((GamePresetPrototype)null!);
        await Pair.RunUntilSynced();
    }
}
