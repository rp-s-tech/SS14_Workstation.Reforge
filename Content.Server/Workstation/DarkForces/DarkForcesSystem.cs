using System.Diagnostics.CodeAnalysis;
using Content.Server.Popups;
using Content.Server.Station.Systems;
using Content.Shared.ActionBlocker;
using Content.Shared.DoAfter;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Workstation.DarkForces;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.DarkForces;

public enum DarkForcesMode : byte { Pontific, Narsi, Ratvar }

[RegisterComponent]
public sealed partial class DarkForcesRuleComponent : Component
{
    [DataField(required: true)] public DarkForcesMode Mode;
    public int Required => Mode == DarkForcesMode.Ratvar ? 3 : 2;
    public int Quorum => Mode == DarkForcesMode.Pontific || SoloStart ? 1 : 2;
    public readonly HashSet<EntityUid> Members = [];
    public readonly HashSet<EntityUid> Targets = [];
    public EntityUid? Altar;
    public DoAfterId? SharedRite;
    public bool SoloStart;
    public bool Won;
    public TimeSpan NextWarning;
    public TimeSpan? FinishAt;
}

[RegisterComponent]
public sealed partial class DarkForcesMemberComponent : Component
{
    public EntityUid Rule;
    public EntityUid Mind;
}

[RegisterComponent]
public sealed partial class DarkForcesAltarComponent : Component
{
    public EntityUid? Rule;
}

public sealed partial class DarkForcesSystem : GameRuleSystem<DarkForcesRuleComponent>
{
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;

    public override void Initialize()
    {
        base.Initialize();
        InitializeSelection();
        InitializeVerbs();
        InitializeRites();
        SubscribeLocalEvent<DarkForcesAltarComponent, ComponentShutdown>(OnAltarLost);
    }

    public bool Enlist(EntityUid ruleId, EntityUid actor)
    {
        if (!TryComp<DarkForcesRuleComponent>(ruleId, out var rule) || rule.Won ||
            !GameTicker.IsGameRuleActive(ruleId) || !_minds.TryGetMind(actor, out var mind, out _) ||
            HasComp<DarkForcesMemberComponent>(actor))
            return false;

        var member = AddComp<DarkForcesMemberComponent>(actor);
        member.Rule = ruleId;
        member.Mind = mind;
        rule.Members.Add(actor);
        return true;
    }

    private bool TryRule(EntityUid actor, [NotNullWhen(true)] out DarkForcesRuleComponent? rule)
    {
        rule = null;
        return TryComp<DarkForcesMemberComponent>(actor, out var member) &&
               _minds.TryGetMind(actor, out var mind, out var data) && mind == member.Mind &&
               data.OwnedEntity == actor && !data.IsVisitingEntity &&
               GameTicker.IsGameRuleActive(member.Rule) &&
               TryComp(member.Rule, out rule);
    }

    private void OnAltarLost(Entity<DarkForcesAltarComponent> ent, ref ComponentShutdown args)
    {
        if (!TryComp<DarkForcesRuleComponent>(ent.Comp.Rule, out var rule) ||
            rule.Altar != ent.Owner || rule.Won)
            return;

        rule.Altar = null;
        rule.Targets.Clear();
        foreach (var actor in rule.Members)
        {
            if (TryRule(actor, out var current) && current == rule)
                _popup.PopupEntity(Loc.GetString("ws-dark-lost"), actor, actor);
        }
    }

    protected override void Ended(Entity<DarkForcesRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        foreach (var actor in rule.Comp.Members)
        {
            if (TryComp<DarkForcesMemberComponent>(actor, out var member) && member.Rule == rule.Owner)
                RemComp<DarkForcesMemberComponent>(actor);
        }

        if (rule.Comp.Altar is { } altar)
        {
            rule.Comp.Altar = null;
            QueueDel(altar);
        }
    }

    private int Nearby(DarkForcesRuleComponent rule, EntityUid altar)
    {
        var count = 0;
        foreach (var other in rule.Members)
        {
            if (TryRule(other, out var team) && team == rule && _mobs.IsAlive(other) &&
                _blocker.CanComplexInteract(other) && _interaction.InRangeAndAccessible(other, altar, 2.5f))
                count++;
        }
        return count;
    }

    private void ShowStatus(EntityUid actor)
    {
        if (!TryRule(actor, out var rule))
            return;

        var key = rule.Altar is not { } altar ? "ws-dark-deploy-needed" :
            rule.Targets.Count < rule.Required ? $"ws-dark-{rule.Mode.ToString().ToLowerInvariant()}-objective" :
            Nearby(rule, altar) < rule.Quorum ? "ws-dark-partner" : "ws-dark-ready";
        _popup.PopupEntity(Loc.GetString("ws-dark-progress", ("count", rule.Targets.Count),
            ("required", rule.Required), ("hint", Loc.GetString(key))), actor, actor);
    }

    public bool CanPerform(EntityUid actor, EntityUid target, DarkRite rite)
    {
        if (!TryRule(actor, out var rule) || rule.Won || TerminatingOrDeleted(target) ||
            !_mobs.IsAlive(actor) || !_blocker.CanComplexInteract(actor) ||
            !_blocker.CanInteract(actor, target))
            return false;

        if (rite == DarkRite.Deploy)
            return actor == target && rule.Altar == null && Transform(actor).GridUid != null &&
                   Transform(actor).ParentUid == Transform(actor).GridUid && _stations.GetOwningStation(actor) != null;

        if (rule.Altar is not { } altar || TerminatingOrDeleted(altar) || !Transform(altar).Anchored ||
            !_interaction.InRangeAndAccessible(actor, target, 1.5f))
            return false;

        if (rite == DarkRite.Finish)
            return target == altar && rule.Targets.Count >= rule.Required && Nearby(rule, altar) >= rule.Quorum;

        return rite == DarkRite.Contribute && rule.Targets.Count < rule.Required &&
               !rule.Members.Contains(target) && !rule.Targets.Contains(target) &&
               Contribute(actor, target, rule, false);
    }

    private bool Contribute(EntityUid actor, EntityUid target, DarkForcesRuleComponent rule, bool apply)
        => rule.Mode switch
        {
            DarkForcesMode.Pontific => Mark(actor, target, rule, apply),
            DarkForcesMode.Narsi => Offer(actor, target, rule, apply),
            DarkForcesMode.Ratvar => Siphon(actor, target, rule, apply),
            _ => false,
        };

    public bool Complete(EntityUid actor, EntityUid target, DarkRite rite)
    {
        if (!CanPerform(actor, target, rite) || !TryRule(actor, out var rule))
            return false;

        var ruleId = Comp<DarkForcesMemberComponent>(actor).Rule;
        switch (rite)
        {
            case DarkRite.Deploy:
                EntProtoId prototype = $"Workstation{rule.Mode}Altar";
                var altar = SpawnAttachedTo(prototype, Transform(actor).Coordinates);
                if (!Transform(altar).Anchored)
                {
                    QueueDel(altar);
                    return false;
                }
                Comp<DarkForcesAltarComponent>(altar).Rule = ruleId;
                rule.Altar = altar;
                break;
            case DarkRite.Contribute:
                if (!Contribute(actor, target, rule, true))
                    return false;
                rule.Targets.Add(target);
                break;
            case DarkRite.Finish:
                rule.Won = true;
                Conclude(ruleId, rule);
                return true;
            default:
                return false;
        }
        ShowStatus(actor);
        return true;
    }
}
