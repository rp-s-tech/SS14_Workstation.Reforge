using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared.Examine;
using Content.Shared.Lock;
using Content.Shared.Popups;
using Content.Shared.Security.Components;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Verbs;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Shared.Security.Systems;

public abstract partial class SharedGenpopSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfgManager = default!;
    [Dependency] protected IGameTiming Timing = default!;
    [Dependency] protected AccessReaderSystem AccessReader = default!;
    [Dependency] private SharedEntityStorageSystem _entityStorage = default!;
    [Dependency] protected SharedIdCardSystem IdCard = default!;
    [Dependency] private LockSystem _lock = default!;
    [Dependency] protected MetaDataSystem MetaDataSystem = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedUserInterfaceSystem _userInterface = default!;

    // CCvar.
    private int _maxNameLength;

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<GenpopLockerComponent, GenpopLockerIdConfiguredMessage>(OnIdConfigured);
        SubscribeLocalEvent<GenpopLockerComponent, StorageCloseAttemptEvent>(OnCloseAttempt);
        SubscribeLocalEvent<GenpopLockerComponent, LockToggleAttemptEvent>(OnLockToggleAttempt);
        SubscribeLocalEvent<GenpopLockerComponent, LockToggledEvent>(OnLockToggled);
        SubscribeLocalEvent<GenpopLockerComponent, GetVerbsEvent<Verb>>(OnGetVerbs);
        SubscribeLocalEvent<GenpopIdCardComponent, ExaminedEvent>(OnExamine);

        Subs.CVar(_cfgManager, CCVars.MaxNameLength, value => _maxNameLength = value, true);
    }

    private void OnIdConfigured(Entity<GenpopLockerComponent> ent, ref GenpopLockerIdConfiguredMessage args)
    {
        if (!TryConfigure(ent, args.Actor, args) && args.Record != null)
            _popup.PopupEntity(Loc.GetString("ws-genpop-rejected"), ent.Owner, args.Actor);
    }

    public bool TryConfigure(Entity<GenpopLockerComponent> ent, EntityUid actor, GenpopLockerIdConfiguredMessage args)
    {
        if (ent.Comp.LinkedId != null || EntityManager.IsQueuedForDeletion(ent.Owner) ||
            string.IsNullOrWhiteSpace(args.Name) || args.Name.Length > _maxNameLength ||
            !float.IsFinite(args.Sentence) || args.Sentence < 0 || args.Sentence > TimeSpan.MaxValue.TotalMinutes / 2 ||
            string.IsNullOrWhiteSpace(args.Crime) || args.Crime.Length > GenpopLockerComponent.MaxCrimeLength)
        {
            return false;
        }

        if (!AccessReader.IsAllowed(actor, ent) || args.Record != null && !ValidateRecord(ent, actor, args))
            return false;

        // We don't spawn the actual ID now because then the locker would eat it.
        // Instead, we just fill in the spot temporarily til the checks pass.
        ent.Comp.LinkedId = EntityUid.Invalid;

        _lock.Lock(ent.Owner, actor);
        _entityStorage.CloseStorage(ent.Owner, actor);

        CreateId(ent, actor, args);
        return true;
    }

    private void OnCloseAttempt(Entity<GenpopLockerComponent> ent, ref StorageCloseAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        // We cancel no matter what. Our second option is just opening the closet.
        if (ent.Comp.LinkedId == null)
        {
            args.Cancelled = true;
        }

        if (args.User is not { } user)
            return;

        if (!AccessReader.IsAllowed(user, ent))
        {
            _popup.PopupEntity(Loc.GetString("lock-comp-has-user-access-fail"), user, user);
            return;
        }

        // my heart yearns for this to be predicted but for some reason opening an entitystorage via
        // verb does not predict it properly.
        _userInterface.TryOpenUi(ent.Owner, GenpopLockerUiKey.Key, user);
    }

    private void OnLockToggleAttempt(Entity<GenpopLockerComponent> ent, ref LockToggleAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        if (ent.Comp.LinkedId == null)
        {
            args.Cancelled = true;
            return;
        }

        // Make sure that we both have the linked ID on our person AND the ID has actually expired.
        // That way, even if someone escapes early, they can't get ahold of their things.
        if (!AccessReader.FindPotentialAccessItems(args.User).Contains(ent.Comp.LinkedId.Value))
        {
            if (!args.Silent)
                _popup.PopupEntity(Loc.GetString("lock-comp-has-user-access-fail"), ent, args.User);
            args.Cancelled = true;
            return;
        }

        if (!TryComp<ExpireIdCardComponent>(ent.Comp.LinkedId.Value, out var expireIdCard) ||
            !expireIdCard.Expired)
        {
            if (!args.Silent)
                _popup.PopupEntity(Loc.GetString("genpop-prisoner-id-popup-not-served"), ent, args.User);
            args.Cancelled = true;
        }
    }

    private void OnLockToggled(Entity<GenpopLockerComponent> ent, ref LockToggledEvent args)
    {
        if (args.Locked)
            return;

        // If we unlock the door, then we're gonna reset the ID.
        CancelIdCard(ent);
    }

    private void OnGetVerbs(Entity<GenpopLockerComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (ent.Comp.LinkedId == null)
            return;

        if (!args.CanAccess || !args.CanComplexInteract || !args.CanInteract)
            return;

        if (!TryComp<ExpireIdCardComponent>(ent.Comp.LinkedId, out var expire) ||
            !TryComp<GenpopIdCardComponent>(ent.Comp.LinkedId, out var genpopId))
            return;

        var user = args.User;
        var card = ent.Comp.LinkedId.Value;
        bool CanManage() => ent.Comp.LinkedId == card &&
            !EntityManager.IsQueuedForDeletion(card) &&
            TryComp<ExpireIdCardComponent>(card, out var current) && current == expire &&
            TryComp<GenpopIdCardComponent>(card, out var sentence) && sentence == genpopId &&
            AccessReader.IsAllowed(user, ent) && CanManageSentence(ent.Owner, card, user);
        bool IsActive() => !expire.Expired && (expire.ExpireTime is not { } end ||
            GetRemainingSentenceTime((card, expire), end) > TimeSpan.Zero);
        var hasAccess = CanManage();
        if (hasAccess && IsActive())
            AddSentenceManagement(ent, user, card, args.Verbs);

        args.Verbs.Add(new Verb // End sentence early.
        {
            Act = () =>
            {
                if (!CanManage() || !IsActive())
                    return;
                OnSentenceAction(card, user, "ws-genpop-early");
                IdCard.ExpireId((card, expire));
            },
            Priority = 13,
            Text = Loc.GetString("genpop-locker-action-end-early"),
            Impact = LogImpact.Medium,
            DoContactInteraction = true,
            Disabled = !hasAccess || !IsActive(),
        });

        args.Verbs.Add(new Verb // Cancel Sentence.
        {
            Act = () =>
            {
                if (!CanManage())
                    return;
                OnSentenceAction(card, user, "ws-genpop-cancel");
                CancelIdCard(ent, user);
            },
            Priority = 12,
            Text = Loc.GetString("genpop-locker-action-clear-id"),
            Impact = LogImpact.Medium,
            DoContactInteraction = true,
            Disabled = !hasAccess,
        });

        if (expire.ExpireTime is not { } expireTime || !IsActive() || genpopId.SentenceDuration <= TimeSpan.Zero)
            return;

        var remaining = GetRemainingSentenceTime((ent.Comp.LinkedId.Value, expire), expireTime);
        var servedTime = 1 - remaining.TotalSeconds / genpopId.SentenceDuration.TotalSeconds;

        args.Verbs.Add(new Verb // Reset Sentence.
        {
            Act = () =>
            {
                if (!CanManage() || !IsActive())
                    return;
                var pauseTime = MetaDataSystem.GetPauseTime(card);
                IdCard.SetExpireTime((card, expire), Timing.CurTime - pauseTime + genpopId.SentenceDuration);
                OnSentenceAction(card, user, "ws-genpop-reset");
            },
            Priority = 11,
            Text = Loc.GetString("genpop-locker-action-reset-sentence", ("percent", Math.Clamp(servedTime, 0, 1) * 100)),
            Impact = LogImpact.Medium,
            DoContactInteraction = true,
            Disabled = !hasAccess,
        });
    }

    private void CancelIdCard(Entity<GenpopLockerComponent> ent, EntityUid? user = null)
    {
        if (ent.Comp.LinkedId == null)
            return;

        var metaData = MetaData(ent);
        MetaDataSystem.SetEntityName(ent, Loc.GetString("genpop-locker-name-default"), metaData);
        MetaDataSystem.SetEntityDescription(ent, Loc.GetString("genpop-locker-desc-default"), metaData);

        var linked = ent.Comp.LinkedId.Value;
        ent.Comp.LinkedId = null;
        _lock.Unlock(ent.Owner, user);
        _entityStorage.OpenStorage(ent.Owner, user);

        // A forced unlock does not confer authority to discharge a prisoner.
        if (user != null && TryComp<ExpireIdCardComponent>(linked, out var expire))
            IdCard.ExpireId((linked, expire));

        Dirty(ent);
    }

    private void OnExamine(Entity<GenpopIdCardComponent> ent, ref ExaminedEvent args)
    {
        // This component holds the contextual data for the sentence end time and other such things.
        if (!TryComp<ExpireIdCardComponent>(ent, out var expireIdCard))
            return;

        if (expireIdCard.Permanent)
        {
            args.PushText(Loc.GetString("genpop-prisoner-id-examine-wait-perm",
                ("crime", ent.Comp.Crime)));
        }
        else
        {
            if (expireIdCard.Expired)
            {
                args.PushText(Loc.GetString("genpop-prisoner-id-examine-served",
                    ("crime", ent.Comp.Crime)));
            }
            else
            {
                if (expireIdCard.ExpireTime is not { } expireTime)
                    return;

                var sentence = ent.Comp.SentenceDuration;
                var served = ent.Comp.SentenceDuration - GetRemainingSentenceTime((ent.Owner, expireIdCard), expireTime);

                args.PushText(Loc.GetString("genpop-prisoner-id-examine-wait",
                    ("minutes", (long) served.TotalMinutes),
                    ("seconds", served.Seconds),
                    ("sentence", sentence.TotalMinutes),
                    ("crime", ent.Comp.Crime)));
            }
        }
    }

    private TimeSpan GetRemainingSentenceTime(Entity<ExpireIdCardComponent> ent, TimeSpan expireTime)
    {
        return expireTime + MetaDataSystem.GetPauseTime(ent.Owner) - Timing.CurTime;
    }

    protected virtual bool ValidateRecord(Entity<GenpopLockerComponent> ent, EntityUid actor,
        GenpopLockerIdConfiguredMessage args) => true;

    protected virtual bool CanManageSentence(EntityUid locker, EntityUid card, EntityUid actor) => true;

    protected virtual void AddSentenceManagement(Entity<GenpopLockerComponent> ent, EntityUid actor,
        EntityUid card, SortedSet<Verb> verbs) { }

    protected virtual void OnSentenceAction(EntityUid card, EntityUid actor, string action) { }

    protected virtual void CreateId(Entity<GenpopLockerComponent> ent, EntityUid actor, GenpopLockerIdConfiguredMessage args)
    {

    }
}
