using Content.Server.Popups;
using Content.Shared.Access.Components;
using Content.Shared.ActionBlocker;
using Content.Shared.Interaction;
using Content.Shared.Security.Components;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;

namespace Content.Server.Security;

public sealed partial class GenpopSystem
{
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private PopupSystem _feedback = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;

    // The existing reset, cancellation and early release verbs must enforce the
    // same checks as the management window. Manual IDs have no record to edit.
    protected override bool CanManageSentence(EntityUid locker, EntityUid card, EntityUid actor) =>
        !_sentences.TryGetValue(card, out var sentence) ||
        (locker == sentence.Locker &&
         !EntityManager.IsQueuedForDeletion(locker) && !EntityManager.IsQueuedForDeletion(card) &&
         !TerminatingOrDeleted(actor) &&
         HasSecurityBadge(actor) && _power.IsPowered(locker) &&
         _blocker.CanInteract(actor, locker) && _interaction.InRangeUnobstructed(actor, locker, range: 2f) &&
         _stations.GetOwningStation(locker) == sentence.Key.OriginStation && IsOriginalFile(sentence) &&
         TryComp<ExpireIdCardComponent>(card, out var expiry) && !expiry.Expired &&
         (expiry.ExpireTime is not { } end || end > Timing.CurTime - MetaDataSystem.GetPauseTime(card)));

    private bool CanEditSentence(Entity<GenpopLockerComponent> locker, EntityUid actor, EntityUid card) =>
        locker.Comp.LinkedId == card && _sentences.ContainsKey(card) &&
        HasComp<GenpopIdCardComponent>(card) && CanManageSentence(locker.Owner, card, actor) &&
        AccessReader.IsAllowed(actor, locker);

    protected override void AddSentenceManagement(Entity<GenpopLockerComponent> ent, EntityUid actor,
        EntityUid card, SortedSet<Verb> verbs)
    {
        if (!CanEditSentence(ent, actor, card))
            return;

        verbs.Add(new Verb
        {
            Text = Loc.GetString("ws-genpop-manage"),
            Priority = 14,
            Act = () =>
            {
                if (CanEditSentence(ent, actor, card))
                    _ui.TryOpenUi(ent.Owner, GenpopLockerUiKey.Key, actor);
            },
        });
    }

    private void OnManageRange(Entity<GenpopLockerComponent> ent, ref BoundUserInterfaceCheckRangeEvent args)
    {
        if (Equals(args.UiKey, GenpopLockerUiKey.Key) && ent.Comp.LinkedId is { } card &&
            !CanEditSentence(ent, args.Actor.Owner, card))
            args.Result = BoundUserInterfaceRangeResult.Fail;
    }

    private void OnManage(Entity<GenpopLockerComponent> ent, ref GenpopManageMessage args)
    {
        const GenpopLockerUiKey key = GenpopLockerUiKey.Key;
        var actor = args.Actor;
        if (!_ui.IsUiOpen(ent.Owner, key, actor))
            return;

        var card = GetEntity(args.Card);
        if (args.Action == GenpopAction.Refresh && CanEditSentence(ent, actor, card))
        {
            var id = Comp<GenpopIdCardComponent>(card);
            var end = Comp<ExpireIdCardComponent>(card).ExpireTime;
            var remaining = end - (Timing.CurTime - MetaDataSystem.GetPauseTime(card));
            _ui.ServerSendUiMessage(ent.Owner, key,
                new GenpopManageState(args.Card, _sentences[card].Prisoner, id.Crime, id.SentenceDuration, remaining), actor);
            return;
        }

        var feedback = args.Action switch
        {
            GenpopAction.Extend when TryExtendSentence(ent, actor, card, args.Minutes) =>
                Loc.GetString("ws-genpop-extended", ("minutes", args.Minutes)),
            GenpopAction.Release when TryReleaseSentence(ent, actor, card) =>
                Loc.GetString("ws-genpop-released"),
            GenpopAction.Print when TryReprintSentence(ent, actor, card) =>
                Loc.GetString("ws-genpop-printed"),
            _ => Loc.GetString("ws-genpop-manage-failed"),
        };
        _ui.CloseUi(ent.Owner, key, actor);
        _feedback.PopupEntity(feedback, ent.Owner, actor);
    }

    public bool TryExtendSentence(Entity<GenpopLockerComponent> locker, EntityUid actor, EntityUid card, int minutes)
    {
        if (minutes is < 1 or > GenpopManageMessage.MaxMinutes ||
            !CanEditSentence(locker, actor, card) ||
            !TryComp<ExpireIdCardComponent>(card, out var expiry) || expiry.ExpireTime is not { } end)
            return false;

        var extra = TimeSpan.FromMinutes(minutes);
        var id = Comp<GenpopIdCardComponent>(card);
        if (id.SentenceDuration > TimeSpan.FromMinutes(GenpopManageMessage.MaxTotalMinutes) - extra ||
            end > TimeSpan.MaxValue - extra)
            return false;

        // Move the deadline by the same amount as the total, preserving time served and paused time.
        var key = _sentences[card].Key;
        id.SentenceDuration += extra;
        Dirty(card, id);
        IdCard.SetExpireTime((card, expiry), end + extra);
        _criminal.TryAddHistory(key, Loc.GetString("ws-genpop-extended", ("minutes", minutes)), Name(actor));
        _records.Synchronize(key);
        _ui.CloseUi(locker.Owner, GenpopLockerUiKey.Key);
        return true;
    }

    public bool TryReleaseSentence(Entity<GenpopLockerComponent> locker, EntityUid actor, EntityUid card)
    {
        if (!CanEditSentence(locker, actor, card) ||
            !TryComp<ExpireIdCardComponent>(card, out var expiry))
            return false;

        OnSentenceAction(card, actor, "ws-genpop-early");
        return IdCard.ExpireId((card, expiry));
    }
}
