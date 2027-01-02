using Content.Shared.Verbs;
using Content.Shared.Workstation.Vampire;

namespace Content.Server.Workstation.Vampire;

public sealed partial class VampireSystem
{
    private void InitializeVerbs()
    {
        SubscribeLocalEvent<GetVerbsEvent<Verb>>(OnVampireVerbs);
    }

    private void OnVampireVerbs(GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        if (args.User == args.Target)
        {
            if (IsMember(args.User))
                AddStatusVerb(args, args.User);

            if (args.CanComplexInteract && HasComp<VampireComponent>(args.User))
                TryAddRiteVerb(args, VampireRite.Rejuvenate, "rejuvenate");
            return;
        }

        if (!args.CanComplexInteract)
            return;

        // Most context menus involve neither a vampire nor a thrall. Avoid
        // checking job, bloodstream and cooldowns for those requests.
        if (HasComp<VampireThrallComponent>(args.Target))
            TryAddRiteVerb(args, VampireRite.Cleanse, "cleanse");

        if (!HasComp<VampireComponent>(args.User))
            return;

        TryAddRiteVerb(args, VampireRite.Feed, "feed");
        TryAddRiteVerb(args, VampireRite.Bind, "bind");
        TryAddRiteVerb(args, VampireRite.Hypnotize, "hypnotize");
    }

    private void AddStatusVerb(GetVerbsEvent<Verb> args, EntityUid actor)
    {
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("ws-vampire-verb-status"),
            Message = Loc.GetString("ws-vampire-hint-status"),
            Act = () => ShowStatus(actor),
        });
    }

    private void TryAddRiteVerb(GetVerbsEvent<Verb> args, VampireRite rite, string key)
    {
        var actor = args.User;
        var target = args.Target;
        if (!CanPerform(actor, target, rite))
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString($"ws-vampire-verb-{key}"),
            Message = Loc.GetString($"ws-vampire-hint-{key}"),
            Act = () => Begin(actor, target, rite),
        });
    }
}
