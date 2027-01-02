#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.GameTicking;
using Content.Server.Workstation.DarkForces;
using Content.Shared.Antag.Components;
using Content.Shared.Antag.Selectors;
using Content.Shared.CCVar;
using Content.Shared.EntityTable;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules.Components;
using Content.Shared.Random;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class DarkPresetTest : GameTest
{
    [TestCase(DarkForcesMode.Pontific, 3, 1)]
    [TestCase(DarkForcesMode.Narsi, 5, 2)]
    [TestCase(DarkForcesMode.Ratvar, 5, 2)]
    [RunOnSide(Side.Server)]
    public void ManualPresetKeepsItsOwnRoleAndStaysOutOfRotation(DarkForcesMode mode, int minimum, int count)
    {
        var id = $"Workstation{mode}";
        EntProtoId ruleId = $"{id}Rule";
        // Use the same lookup as setgamepreset, without changing the pool's current round.
        var ticker = Server.System<ServerGameTicker>();
        Assert.That(ticker.TryFindGamePreset(id, out var preset), Is.True);
        Assert.That(preset!.ID, Is.EqualTo(id));
        Assert.That(preset.MinPlayers, Is.EqualTo(minimum));
        Assert.That(preset.ShowInVote, Is.False);
        Assert.That(preset.Rules, Does.Contain(ruleId));

        var weights = Server.CfgMan.GetCVar(CCVars.SecretWeightPrototype);
        Assert.That(SProtoMan.Index<WeightedRandomPrototype>(weights).Weights.Keys, Does.Not.Contain(id));
        EntProtoId dynamicId = "DynamicRule";
        var dynamicRule = ComponentOf<DynamicRuleComponent>(dynamicId);
        var pool = Server.System<EntityTableSystem>().ListSpawns(dynamicRule.Table).Select(item => item.spawn);
        Assert.That(pool, Does.Not.Contain(ruleId));

        Assert.That(ComponentOf<GameRuleComponent>(ruleId).MinPlayers, Is.EqualTo(minimum));
        Assert.That(ComponentOf<DarkForcesRuleComponent>(ruleId).Mode, Is.EqualTo(mode));
        var selection = ComponentOf<AntagSelectionComponent>(ruleId);
        Assert.That(selection.SelectionTime, Is.EqualTo(AntagSelectionTime.RuleStarted));
        Assert.That(selection.LateJoinAdditional, Is.False);
        Assert.That(selection.Antags, Has.Length.EqualTo(1));
        var selector = selection.Antags.Single();
        Assert.That(selector, Is.TypeOf<FixedAntagCount>());
        Assert.That(((FixedAntagCount) selector).Count, Is.EqualTo(count));
        Assert.That(selector.Proto.Id, Is.EqualTo(id));

        var spec = SProtoMan.Index(selector.Proto);
        Assert.That(spec.PrefRoles.Single().Id, Is.EqualTo(id));
        var role = SProtoMan.Index(spec.PrefRoles.Single());
        Assert.That(role.Antagonist && role.SetPreference, Is.True);
        var requirements = Server.System<Content.Shared.Roles.SharedRoleSystem>().GetRoleRequirements(role);
        Assert.That(requirements, Is.Not.Null);
        var playtime = requirements!.OfType<OverallPlaytimeRequirement>().Single();
        Assert.That(playtime.Time, Is.EqualTo(TimeSpan.FromHours(20)));

        Assert.That(spec.MindRoles, Is.Not.Null);
        var mind = ComponentOf<MindRoleComponent>(spec.MindRoles!.Single());
        Assert.That(mind.Antag && mind.ExclusiveAntag, Is.True);
        Assert.That(mind.AntagPrototype?.Id, Is.EqualTo(id));
        Assert.That(mind.RoleType?.Id, Is.EqualTo(count == 1 ? "SoloAntagonist" : "TeamAntagonist"));
    }

    private T ComponentOf<T>(EntProtoId id) where T : Component, new()
    {
        var prototype = SProtoMan.Index(id);
        Assert.That(prototype.TryComp<T>(out var component, SEntMan.ComponentFactory), Is.True, id.Id);
        return component!;
    }
}
