using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Mind.Components;
using Content.Shared.Workstation.Vampire;
using Robust.Shared.Network;

namespace Content.Server.Workstation.Vampire;

// DoAfter only listens for damage on its user. Track interruptions on either
// participant without losing a hit healed or a mind returned in the same tick.
[RegisterComponent]
public sealed partial class VampireRiteParticipantComponent : Component
{
    public uint Revision;
}

public sealed partial class VampireSystem
{
    [Dependency] private SharedDoAfterSystem _riteDoAfter = default!;
    [Dependency] private SharedTransformSystem _riteTransform = default!;

    private void InitializeRites()
    {
        // A priest has no VampireComponent. Both roles receive these events on their own body.
        SubscribeLocalEvent<DoAfterComponent, DoAfterAttemptEvent<VampireRiteDoAfterEvent>>(OnRiteAttempt);
        SubscribeLocalEvent<DoAfterComponent, VampireRiteDoAfterEvent>(OnRiteFinished);
        SubscribeLocalEvent<VampireRiteParticipantComponent, DamageChangedEvent>(OnRiteDamage);
        SubscribeLocalEvent<VampireRiteParticipantComponent, MindRemovedMessage>(OnRiteMindRemoved);
    }

    private void OnRiteDamage(Entity<VampireRiteParticipantComponent> ent, ref DamageChangedEvent args)
    {
        if (args.InterruptsDoAfters && args.DamageIncreased)
            ent.Comp.Revision++;
    }

    private void OnRiteMindRemoved(Entity<VampireRiteParticipantComponent> ent, ref MindRemovedMessage args)
    {
        ent.Comp.Revision++;
    }

    public bool Begin(EntityUid actor, EntityUid target, VampireRite rite)
    {
        if (!CanPerform(actor, target, rite) ||
            !_minds.TryGetMind(actor, out var actorMind, out var user) ||
            !_minds.TryGetMind(target, out var targetMind, out var victim))
            return false;

        var seconds = rite switch
        {
            VampireRite.Feed => 5f,
            VampireRite.Bind => 8f,
            VampireRite.Hypnotize => 2f,
            VampireRite.Rejuvenate => 3f,
            VampireRite.Cleanse => 6f,
            _ => throw new ArgumentOutOfRangeException(nameof(rite)),
        };
        var ev = new VampireRiteDoAfterEvent(rite, actorMind, user.UserId,
            targetMind, victim.UserId, Transform(target).Coordinates,
            EnsureComp<VampireRiteParticipantComponent>(actor).Revision,
            EnsureComp<VampireRiteParticipantComponent>(target).Revision);
        return _riteDoAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, actor, seconds, ev, actor, target)
        {
            AttemptFrequency = AttemptFrequency.EveryTick,
            BreakOnMove = true,
            BreakOnDamage = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
            CancelDuplicate = false,
        });
    }

    private bool SameParticipant(EntityUid body, EntityUid mind, NetUserId? owner, uint revision)
    {
        return TryComp<VampireRiteParticipantComponent>(body, out var participant) && participant.Revision == revision &&
               _minds.TryGetMind(body, out var current, out var data) && current == mind &&
               data.UserId == owner && data.OwnedEntity == body && !data.IsVisitingEntity;
    }

    private bool RiteStillValid(EntityUid actor, EntityUid target, VampireRiteDoAfterEvent ev)
    {
        // BreakOnMove only compares the target's distance from the user. Also catch
        // a victim circling the user without changing that distance.
        return ev.User == actor && ev.Args.NetTarget == GetNetEntity(target) &&
               SameParticipant(actor, ev.ActorMind, ev.ActorOwner, ev.ActorRevision) &&
               SameParticipant(target, ev.TargetMind, ev.TargetOwner, ev.TargetRevision) &&
               Exists(ev.TargetPosition.EntityId) &&
               _riteTransform.InRange(Transform(target).Coordinates, ev.TargetPosition, ev.Args.MovementThreshold) &&
               CanPerform(actor, target, ev.Rite);
    }

    private void OnRiteAttempt(Entity<DoAfterComponent> actor, ref DoAfterAttemptEvent<VampireRiteDoAfterEvent> args)
    {
        if (args.Event.Target is not { } target || !RiteStillValid(actor.Owner, target, args.Event))
            args.Cancel();
    }

    private void OnRiteFinished(Entity<DoAfterComponent> actor, ref VampireRiteDoAfterEvent args)
    {
        if (!args.Cancelled && !args.Handled && args.Target is { } target &&
            RiteStillValid(actor.Owner, target, args))
            args.Handled = Complete(actor.Owner, target, args.Rite);
    }
}
