using Content.Shared.Verbs;
using Content.Shared.Workstation.DarkForces;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    private void InitializeVerbs()
    {
        SubscribeLocalEvent<GetVerbsEvent<Verb>>(OnRiteVerbs);
    }

    private void OnRiteVerbs(GetVerbsEvent<Verb> args)
    {
        var actor = args.User;
        var target = args.Target;
        if (!args.CanAccess || !args.CanInteract || !TryRule(actor, out var rule) || rule.Won)
            return;

        var self = actor == target;
        var altar = rule.Altar == target;
        if (self || altar)
        {
            // Keep progress accessible even when the final rite is not available yet.
            args.Verbs.Add(new Verb
            {
                Text = Loc.GetString("ws-dark-verb-status"),
                Message = Loc.GetString("ws-dark-hint-status"),
                Act = () => ShowStatus(actor),
            });
        }

        var rite = self ? DarkRite.Deploy : altar ? DarkRite.Finish : DarkRite.Contribute;
        if (!args.CanComplexInteract || !CanPerform(actor, target, rite))
            return;

        var key = rite switch
        {
            DarkRite.Deploy => "deploy",
            DarkRite.Finish => "finish",
            _ => rule.Mode.ToString().ToLowerInvariant(),
        };
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString($"ws-dark-verb-{key}"),
            Message = Loc.GetString($"ws-dark-hint-{key}"),
            Act = () => Begin(actor, target, rite),
        });
    }
}
