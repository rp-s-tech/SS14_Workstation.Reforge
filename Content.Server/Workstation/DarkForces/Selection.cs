using Content.Server.Antag;
using Content.Server.Chat.Managers;
using Content.Shared.Antag;
using Content.Shared.GameTicking;
using Robust.Shared.Player;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private IChatManager _selectionChat = default!;

    private void InitializeSelection()
    {
        SubscribeLocalEvent<DarkForcesRuleComponent, AfterAntagEntitySelectedEvent>(OnAntagSelected);
        SubscribeLocalEvent<RulePlayerJobsAssignedEvent>(CheckStartingRoster, after: [typeof(ServerAntagSelectionSystem)]);
    }

    private void OnAntagSelected(Entity<DarkForcesRuleComponent> rule, ref AfterAntagEntitySelectedEvent args)
    {
        // Selection already transferred the mind, added its role and sent the briefing.
        // At round start this event precedes the transition to InRound.
        if (rule.Owner != args.GameRule.Owner || !GameTicker.IsGameRuleActive(rule.Owner))
            return;

        if (!Enlist(rule.Owner, args.EntityUid))
            Log.Warning($"Could not enlist {ToPrettyString(args.EntityUid)} in {ToPrettyString(rule.Owner)}.");
    }

    private void CheckStartingRoster(RulePlayerJobsAssignedEvent args)
    {
        // RuleStarted presets select from the crew during this event. Never fill
        // empty slots by bypassing preferences, job restrictions or role bans.
        foreach (var rule in GameTicker.GetActiveGameRules<DarkForcesRuleComponent>())
        {
            if (rule.Comp.Members.Count >= rule.Comp.Quorum)
                continue;

            var id = MetaData(rule.Owner).EntityPrototype?.ID ?? ToPrettyString(rule.Owner);
            if (rule.Comp.Members.Count == 0)
            {
                _selectionChat.SendAdminAnnouncement(Loc.GetString("ws-dark-no-antags", ("rule", id)));
                continue;
            }

            rule.Comp.SoloStart = true;
            var message = Loc.GetString("ws-dark-solo", ("rule", id));
            _selectionChat.SendAdminAnnouncement(message);
            foreach (var actor in rule.Comp.Members)
            {
                if (TryComp<ActorComponent>(actor, out var player))
                    _selectionChat.DispatchServerMessage(player.PlayerSession, message, suppressLog: true);
            }
        }
    }
}
