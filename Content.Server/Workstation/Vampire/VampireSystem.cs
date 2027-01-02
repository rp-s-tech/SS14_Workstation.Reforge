using System.Diagnostics.CodeAnalysis;
using Content.Server.Antag;
using Content.Server.Chat.Managers;
using Content.Server.Popups;
using Content.Server.Roles;
using Content.Shared.ActionBlocker;
using Content.Shared.Antag;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Workstation.Vampire;

namespace Content.Server.Workstation.Vampire;

[RegisterComponent]
public sealed partial class VampireBriefingComponent : Component;

[RegisterComponent]
public sealed partial class VampireRuleComponent : Component
{
    public EntityUid? Vampire;
    public int FinalBlood;
    public int FinalVictims;
    public TimeSpan NextCheck;
}

[RegisterComponent]
public sealed partial class VampireComponent : Component
{
    public EntityUid Rule;
    public EntityUid Mind;
    public EntityUid? Thrall;
    public int Blood;
    public int Total;
    public readonly HashSet<EntityUid> Victims = [];
    public TimeSpan NextHeal;
    public TimeSpan NextHypnosis;
    public TimeSpan NextHoly;
}

[RegisterComponent]
public sealed partial class VampireThrallComponent : Component
{
    public EntityUid Master;
    public EntityUid Mind;
}

public sealed partial class VampireSystem : GameRuleSystem<VampireRuleComponent>
{
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private IChatManager _chat = default!;

    public override void Initialize()
    {
        base.Initialize();
        InitializeVerbs();
        InitializeRites();
        SubscribeLocalEvent<VampireBriefingComponent, GetBriefingEvent>(OnBriefing, after: [typeof(RoleBriefingSystem)]);
        SubscribeLocalEvent<VampireRuleComponent, AfterAntagEntitySelectedEvent>(OnSelected);
        SubscribeLocalEvent<RulePlayerJobsAssignedEvent>(CheckRoster, after: [typeof(ServerAntagSelectionSystem)]);
        SubscribeLocalEvent<VampireComponent, ComponentShutdown>(OnMasterRemoved);
        SubscribeLocalEvent<VampireThrallComponent, EntityTerminatingEvent>(OnThrallRemoved);
    }

    private void OnSelected(Entity<VampireRuleComponent> rule, ref AfterAntagEntitySelectedEvent args)
    {
        if (rule.Owner == args.GameRule.Owner && !Enlist(rule.Owner, args.EntityUid))
            Log.Warning($"Could not enlist {ToPrettyString(args.EntityUid)} as vampire.");
    }

    private void CheckRoster(RulePlayerJobsAssignedEvent args)
    {
        foreach (var rule in GameTicker.GetActiveGameRules<VampireRuleComponent>())
        {
            if (rule.Comp.Vampire == null)
                _chat.SendAdminAnnouncement(Loc.GetString("ws-vampire-no-candidate"));
        }
    }

    public bool Enlist(EntityUid rule, EntityUid actor)
    {
        if (!TryComp<VampireRuleComponent>(rule, out var state) || state.Vampire != null ||
            !GameTicker.IsGameRuleActive(rule) || HasComp<VampireComponent>(actor) ||
            HasComp<VampireThrallComponent>(actor) || !_minds.TryGetMind(actor, out var mind, out var data) ||
            data.OwnedEntity != actor || IsChaplain(actor))
            return false;

        var vampire = AddComp<VampireComponent>(actor);
        vampire.Rule = rule;
        vampire.Mind = mind;
        state.Vampire = actor;
        return true;
    }

    private bool OwnsBody(EntityUid actor, EntityUid mind)
        => _minds.TryGetMind(actor, out var id, out var data) && id == mind && data.OwnedEntity == actor;

    private bool Current(EntityUid actor, [NotNullWhen(true)] out VampireComponent? vampire)
        => TryComp(actor, out vampire) && OwnsBody(actor, vampire.Mind) &&
           TryComp<VampireRuleComponent>(vampire.Rule, out var rule) && rule.Vampire == actor &&
           GameTicker.IsGameRuleActive(vampire.Rule);

    private bool HasServant(EntityUid actor, VampireComponent vampire)
        => vampire.Thrall is { } target && TryComp<VampireThrallComponent>(target, out var thrall) &&
           thrall.Master == actor && OwnsBody(target, thrall.Mind) && _mobs.IsAlive(target);

    private bool IsMember(EntityUid actor)
        => Current(actor, out _) || TryComp<VampireThrallComponent>(actor, out var thrall) &&
           OwnsBody(actor, thrall.Mind) && Current(thrall.Master, out var master) && master.Thrall == actor;

    public bool CanPerform(EntityUid actor, EntityUid target, VampireRite rite)
    {
        if (TerminatingOrDeleted(actor) || TerminatingOrDeleted(target) ||
            !_mobs.IsAlive(actor) || !_blocker.CanComplexInteract(actor) || !_blocker.CanInteract(actor, target) ||
            !_interaction.InRangeAndAccessible(actor, target, 1.5f))
            return false;

        if (rite == VampireRite.Cleanse)
            return CanCleanse(actor, target) && IsMember(target);

        if (!Current(actor, out var vampire) || !_minds.TryGetMind(actor, out _, out var data) || data.IsVisitingEntity)
            return false;

        if (rite == VampireRite.Rejuvenate)
            return actor == target && Rejuvenate(actor, vampire, false);

        return actor != target && HasComp<HumanoidProfileComponent>(target) &&
               !HasComp<VampireComponent>(target) && !HasComp<VampireThrallComponent>(target) &&
               !Protected(target) && UsePower(actor, target, vampire, rite, false);
    }

    private bool UsePower(EntityUid actor, EntityUid target, VampireComponent vampire, VampireRite rite, bool apply)
        => rite switch
        {
            VampireRite.Feed => Feed(actor, target, vampire, apply),
            VampireRite.Bind => Bind(actor, target, vampire, apply),
            VampireRite.Hypnotize => Hypnotize(actor, target, vampire, apply),
            VampireRite.Rejuvenate => Rejuvenate(actor, vampire, apply),
            _ => false,
        };

    public bool Complete(EntityUid actor, EntityUid target, VampireRite rite)
    {
        if (!CanPerform(actor, target, rite))
            return false;

        if (rite == VampireRite.Cleanse)
        {
            Release(target);
            _popup.PopupEntity(Loc.GetString("ws-vampire-cleansed"), actor, actor);
            return true;
        }

        if (!Current(actor, out var vampire) || !UsePower(actor, target, vampire, rite, true))
            return false;

        if (rite is VampireRite.Feed or VampireRite.Hypnotize)
            ShowStatus(actor);
        return true;
    }

    private void OnMasterRemoved(Entity<VampireComponent> actor, ref ComponentShutdown args)
    {
        // The body may be destroyed before the round summary is assembled.
        if (TryComp<VampireRuleComponent>(actor.Comp.Rule, out var rule))
        {
            rule.FinalBlood = actor.Comp.Total;
            rule.FinalVictims = actor.Comp.Victims.Count;
        }

        if (actor.Comp.Thrall is { } thrall)
            Release(thrall);
    }

    private void OnThrallRemoved(Entity<VampireThrallComponent> ent, ref EntityTerminatingEvent args)
        => Release(ent.Owner);

    protected override void ActiveTick(EntityUid uid, VampireRuleComponent component,
        GameRuleComponent gameRule, float frameTime)
    {
        if (component.Vampire is not { } actor || !TryComp<VampireComponent>(actor, out var vampire))
            return;

        if (vampire.Thrall is { } target &&
            (_mobs.IsDead(actor) || !OwnsBody(actor, vampire.Mind) ||
             !TryComp<VampireThrallComponent>(target, out var thrall) ||
             !OwnsBody(target, thrall.Mind) || _mobs.IsDead(target)))
        {
            Release(target);
            vampire.Thrall = null;
        }

        if (component.NextCheck > Timing.CurTime)
            return;
        component.NextCheck = Timing.CurTime + TimeSpan.FromSeconds(1);
        HolyTick(actor, vampire);
    }

    protected override void Ended(Entity<VampireRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        if (rule.Comp.Vampire is { } actor && TryComp<VampireComponent>(actor, out var vampire) &&
            vampire.Rule == rule.Owner)
            RemComp<VampireComponent>(actor);
    }

    public bool HasWon(EntityUid actor)
        => Current(actor, out var vampire) && _mobs.IsAlive(actor) &&
           vampire.Total >= 100 && vampire.Victims.Count >= 3 && HasServant(actor, vampire);

    private void OnBriefing(Entity<VampireBriefingComponent> role, ref GetBriefingEvent args)
    {
        if (args.Mind.Comp.OwnedEntity is { } actor && GetStatus(actor) is { } text)
            args.Append(text);
    }

    private void ShowStatus(EntityUid actor)
    {
        if (GetStatus(actor) is { } text)
            _popup.PopupEntity(text, actor, actor);
    }

    private string? GetStatus(EntityUid actor)
    {
        if (!IsMember(actor))
            return null;
        if (TryComp<VampireThrallComponent>(actor, out var thrall))
            return Loc.GetString("ws-thrall-status", ("master", thrall.Master));

        var vampire = Comp<VampireComponent>(actor);
        return Loc.GetString("ws-vampire-status", ("blood", vampire.Blood),
            ("total", vampire.Total), ("victims", vampire.Victims.Count),
            ("thrall", Loc.GetString(HasServant(actor, vampire) ? "ws-thrall-present" : "ws-thrall-absent")));
    }

    protected override void AppendRoundEndText(Entity<VampireRuleComponent> rule, ref RoundEndTextAppendEvent args)
    {
        if (rule.Comp.Vampire is not { } actor)
            return;
        TryComp<VampireComponent>(actor, out var vampire);
        args.AddLine(Loc.GetString(HasWon(actor) ? "ws-vampire-won" : "ws-vampire-lost",
            ("total", vampire?.Total ?? rule.Comp.FinalBlood), ("victims", vampire?.Victims.Count ?? rule.Comp.FinalVictims)));
        if (vampire?.Thrall is { } thrall && HasServant(actor, vampire))
            args.AddLine(Loc.GetString("ws-vampire-servant", ("servant", thrall)));
    }
}
