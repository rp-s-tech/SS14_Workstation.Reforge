using Content.Server.Chat.Systems;
using Content.Server.RoundEnd;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.Pinpointer;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private ChatSystem _riteAnnouncements = default!;
    [Dependency] private NavMapSystem _riteNavigation = default!;
    [Dependency] private RoundEndSystem _riteRoundEnd = default!;

    public void WarnCrew(EntityUid actor)
    {
        if (GameTicker.RunLevel != GameRunLevel.InRound ||
            !TryRule(actor, out var rule) || rule.Won || rule.NextWarning > Timing.CurTime ||
            rule.Altar is not { } altar || TerminatingOrDeleted(altar))
            return;

        // Interrupting and restarting a rite must not flood station announcements.
        rule.NextWarning = Timing.CurTime + TimeSpan.FromSeconds(10);
        var location = _riteNavigation.TryGetNearestBeacon(altar, out var beacon, out _)
            ? FormattedMessage.RemoveMarkupPermissive(beacon.Value.Comp.Text!)
            : Loc.GetString("ws-dark-no-beacon");
        _riteAnnouncements.DispatchGlobalAnnouncement(
            Loc.GetString("ws-dark-rite-warning", ("location", location)),
            colorOverride: Color.Red);
    }

    private void Conclude(EntityUid ruleId, DarkForcesRuleComponent rule)
    {
        if (!rule.Won || rule.FinishAt != null || GameTicker.RunLevel != GameRunLevel.InRound ||
            !HasComp<ActiveGameRuleComponent>(ruleId))
            return;

        rule.FinishAt = Timing.CurTime + TimeSpan.FromSeconds(10);
        _riteAnnouncements.DispatchGlobalAnnouncement(
            Loc.GetString($"ws-dark-{rule.Mode.ToString().ToLowerInvariant()}-victory"));
    }

    // Keep the grace period on the active rule. A cancelled rule or a new shift
    // cannot inherit a pending round end from a previous ritual.
    protected override void ActiveTick(EntityUid uid, DarkForcesRuleComponent component,
        GameRuleComponent gameRule, float frameTime)
    {
        if (component.FinishAt is not { } end || Timing.CurTime < end)
            return;

        component.FinishAt = null;
        if (component.Won && GameTicker.RunLevel == GameRunLevel.InRound)
            _riteRoundEnd.EndRound();
    }

    protected override void AppendRoundEndText(Entity<DarkForcesRuleComponent> rule, ref RoundEndTextAppendEvent args)
    {
        if (rule.Comp.Members.Count == 0)
            return;

        var mode = Loc.GetString($"ws-dark-{rule.Comp.Mode.ToString().ToLowerInvariant()}-name");
        args.AddLine(Loc.GetString(rule.Comp.Won ? "ws-dark-result-won" : "ws-dark-result-stopped",
            ("mode", mode),
            ("count", rule.Comp.Targets.Count),
            ("required", rule.Comp.Required)));
    }
}
