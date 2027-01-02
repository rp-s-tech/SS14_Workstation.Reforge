using Content.Shared.DoAfter;
using Content.Shared.Workstation.DarkForces;

namespace Content.Server.Workstation.DarkForces;

public sealed partial class DarkForcesSystem
{
    [Dependency] private SharedDoAfterSystem _riteDoAfter = default!;

    private void InitializeRites()
    {
        SubscribeLocalEvent<DarkForcesMemberComponent, DoAfterAttemptEvent<DarkRiteDoAfterEvent>>(OnRiteAttempt);
        SubscribeLocalEvent<DarkForcesMemberComponent, DarkRiteDoAfterEvent>(OnRiteFinished);
    }

    public bool Begin(EntityUid actor, EntityUid target, DarkRite rite)
    {
        if (!TryComp<DarkForcesMemberComponent>(actor, out var member) ||
            !TryRule(actor, out var rule) || !CanPerform(actor, target, rite))
            return false;

        // Different members may gather offerings concurrently, but share one altar.
        var shared = rite is DarkRite.Deploy or DarkRite.Finish;
        if (shared && _riteDoAfter.IsRunning(rule.SharedRite))
            return false;

        var seconds = rite switch
        {
            DarkRite.Deploy => 4f,
            DarkRite.Contribute => 5f,
            DarkRite.Finish => 15f,
            _ => throw new ArgumentOutOfRangeException(nameof(rite)),
        };
        var ev = new DarkRiteDoAfterEvent(rite, member.Rule);
        var args = new DoAfterArgs(EntityManager, actor, seconds, ev, actor, target)
        {
            AttemptFrequency = AttemptFrequency.EveryTick,
            BreakOnMove = true,
            BreakOnDamage = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
            CancelDuplicate = false,
        };
        if (!_riteDoAfter.TryStartDoAfter(args, out var id))
            return false;

        if (shared)
            rule.SharedRite = id;
        if (rite == DarkRite.Finish)
            WarnCrew(actor);

        return true;
    }

    private void OnRiteAttempt(Entity<DarkForcesMemberComponent> actor, ref DoAfterAttemptEvent<DarkRiteDoAfterEvent> args)
    {
        if (args.Event.Rule != actor.Comp.Rule || args.DoAfter.Args.Target is not { } target ||
            !CanPerform(actor.Owner, target, args.Event.Rite))
            args.Cancel();
    }

    private void OnRiteFinished(Entity<DarkForcesMemberComponent> actor, ref DarkRiteDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.User != actor.Owner ||
            args.Rule != actor.Comp.Rule || args.Target is not { } target ||
            !CanPerform(actor.Owner, target, args.Rite))
            return;

        args.Handled = Complete(actor.Owner, target, args.Rite);
    }
}
