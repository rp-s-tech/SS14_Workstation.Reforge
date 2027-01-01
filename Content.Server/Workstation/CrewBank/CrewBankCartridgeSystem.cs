using System.Linq;
using Content.Server.Workstation.Bank;
using Content.Shared.CartridgeLoader;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.PDA;
using Content.Shared.Workstation.CrewBank;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.CrewBank;

public sealed partial class CrewBankCartridgeSystem : EntitySystem
{
    [Dependency] private CrewBankSystem _bank = default!;
    [Dependency] private CartridgeLoaderSystem _loader = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private IGameTiming _timing = default!;

    // Public numbers are round-local aliases. Never send user IDs or character slots.
    private readonly Dictionary<CrewAccountId, int> _numbers = new();
    private readonly Dictionary<EntityUid, Viewer> _viewers = new();
    private int _nextNumber = 1001;
    private int _nextToken = 1;

    private sealed class Viewer(EntityUid actor)
    {
        public readonly EntityUid Actor = actor;
        public EntityUid? Card;
        public CrewBankUiState? Last;
        public TimeSpan NextUpdate;
        public TimeSpan NextRefresh;
        public TimeSpan NextTransfer;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<CrewBankCartridgeComponent, CartridgeUiReadyEvent>(OnReady);
        SubscribeLocalEvent<CrewBankCartridgeComponent, CartridgeMessageEvent>(OnMessage);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _numbers.Clear();
            _viewers.Clear();
        });
    }

    private int Number(CrewAccountId account)
    {
        if (!_numbers.TryGetValue(account, out var number))
            _numbers[account] = number = _nextNumber++;

        return number;
    }

    private bool TryOwner(EntityUid pda, EntityUid actor, out CrewAccountId owner)
    {
        owner = default;
        return TryComp<PdaComponent>(pda, out var device) &&
               device.ContainedId is { } card &&
               _loader.HasProgram<CrewBankCartridgeComponent>(pda) &&
               _bank.TryGetAccount(actor, out owner) &&
               _bank.TryGetAccountForCard(card, out var cardOwner) &&
               owner == cardOwner;
    }

    public CrewBankUiState GetState(EntityUid pda, EntityUid actor)
    {
        if (!_bank.Enabled)
            return new CrewBankUiState { Status = Loc.GetString("ws-crew-bank-disabled") };

        if (!TryOwner(pda, actor, out var owner) ||
            !_bank.TryGetDetails(owner, out var name, out _, out var station) ||
            !_bank.Ledger.TryGetBalance(owner, out var balance))
            return new CrewBankUiState { Status = Loc.GetString("ws-crew-bank-no-account") };

        var state = new CrewBankUiState { OwnerId = Number(owner), OwnerName = name, Balance = balance };
        if (_bank.TryGetSalary(owner, out var salary, out var remaining))
        {
            state.Salary = salary;
            state.RemainingSeconds = Math.Max(0, (int) Math.Ceiling(remaining.TotalSeconds));
        }

        foreach (var peer in _bank.Accounts)
        {
            if (peer != owner && _bank.TryGetDetails(peer, out var peerName, out _, out var other) && other == station)
                state.Contacts.Add(new CrewBankContact(Number(peer), peerName));
        }

        state.Contacts.Sort((a, b) =>
        {
            var order = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        });

        var entries = _bank.Ledger.GetStatement(owner);
        for (var i = Math.Max(0, entries.Count - 10); i < entries.Count; i++)
        {
            var entry = entries[i];
            var kind = entry.Kind switch
            {
                CrewPaymentKind.Opening => Loc.GetString("ws-crew-bank-opening"),
                CrewPaymentKind.Salary => Loc.GetString("ws-crew-bank-salary"),
                CrewPaymentKind.Bonus => Loc.GetString("ws-crew-bank-bonus"),
                CrewPaymentKind.Transfer => Loc.GetString("ws-crew-bank-transfer"),
                _ => throw new ArgumentOutOfRangeException(),
            };
            var peerName = entry.Counterparty is { } peer && _bank.TryGetDetails(peer, out var label, out _, out _)
                ? label
                : string.Empty;
            state.History.Add(new CrewBankEntry(kind, entry.Amount, entry.Balance, peerName));
        }

        return state;
    }

    public bool TryTransfer(EntityUid pda, EntityUid actor, int ownerId, int recipientId, int amount)
        => TryTransfer(pda, actor, ownerId, recipientId, amount, _nextToken++);

    private bool TryTransfer(EntityUid pda, EntityUid actor, int ownerId, int recipientId, int amount, int token)
    {
        if (amount <= 0 || !TryOwner(pda, actor, out var owner) || Number(owner) != ownerId ||
            !_bank.TryGetDetails(owner, out _, out _, out var station))
            return false;

        // A displayed directory may be stale. Resolve both memberships again at posting time.
        foreach (var peer in _bank.Accounts)
        {
            if (peer != owner && _numbers.TryGetValue(peer, out var number) && number == recipientId &&
                _bank.TryGetDetails(peer, out _, out _, out var other) && other == station)
                return _bank.Ledger.TryTransfer(owner, peer, amount, $"pda-{token}");
        }

        return false;
    }

    private bool CanView(EntityUid pda, EntityUid actor)
        => TryComp<CartridgeLoaderComponent>(pda, out var loader) &&
           HasComp<CrewBankCartridgeComponent>(loader.ActiveProgram) &&
           _ui.IsUiOpen(pda, PdaUiKey.Key, actor) &&
           _interaction.InRangeAndAccessible(actor, pda);

    private void OnReady(Entity<CrewBankCartridgeComponent> ent, ref CartridgeUiReadyEvent args)
    {
        var pda = args.Loader.Owner;
        foreach (var actor in _ui.GetActors(pda, PdaUiKey.Key))
        {
            if (!CanView(pda, actor))
                continue;

            var viewer = new Viewer(actor);
            _viewers[pda] = viewer;
            Publish(pda, viewer, GetState(pda, actor));
            break;
        }
    }

    private void OnMessage(Entity<CrewBankCartridgeComponent> ent, ref CartridgeMessageEvent args)
    {
        if (args is not CrewBankUiMessage message)
            return;

        var pda = GetEntity(args.LoaderUid);
        if (!_viewers.TryGetValue(pda, out var viewer) || viewer.Actor != args.Actor ||
            !CanView(pda, args.Actor) || viewer.Last is not { } last)
            return;

        if (message.RecipientId == 0 && message.Amount == 0)
        {
            if (_timing.CurTime < viewer.NextRefresh)
                return;

            viewer.NextRefresh = _timing.CurTime + TimeSpan.FromMilliseconds(500);
            Publish(pda, viewer, GetState(pda, args.Actor));
            return;
        }

        // Consume a server-issued token once per submission, including rejected payments.
        if (message.Token != last.Token)
            return;

        var changed = message.OwnerId != last.OwnerId ||
                      viewer.Card != CompOrNull<PdaComponent>(pda)?.ContainedId;
        var slow = _timing.CurTime < viewer.NextTransfer;
        var sent = !changed && !slow && TryTransfer(pda, args.Actor, message.OwnerId, message.RecipientId,
            message.Amount, message.Token);
        if (!slow)
            viewer.NextTransfer = _timing.CurTime + TimeSpan.FromMilliseconds(500);

        var state = GetState(pda, args.Actor);
        state.LastRequest = message.Request;
        state.Sent = sent;
        if (state.OwnerId != 0)
        {
            state.Status = changed ? Loc.GetString("ws-crew-bank-changed")
                : slow ? Loc.GetString("ws-crew-bank-slow")
                : sent ? Loc.GetString("ws-crew-bank-sent") : Loc.GetString("ws-crew-bank-invalid");
        }
        Publish(pda, viewer, state, renewToken: true);
    }

    private void Publish(EntityUid pda, Viewer viewer, CrewBankUiState state, bool renewToken = false)
    {
        var card = CompOrNull<PdaComponent>(pda)?.ContainedId;
        // A background salary refresh must not invalidate an in-flight transfer.
        state.Token = !renewToken && viewer.Card == card && viewer.Last is { } last &&
                      last.OwnerId == state.OwnerId ? last.Token : _nextToken++;
        viewer.Card = card;
        viewer.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(2);
        viewer.Last = state;
        _ui.ServerSendUiMessage(pda, PdaUiKey.Key, new CrewBankDeliveryMessage(state), viewer.Actor);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        foreach (var (pda, viewer) in _viewers)
        {
            var changed = viewer.Card != CompOrNull<PdaComponent>(pda)?.ContainedId;
            if (!changed && _timing.CurTime < viewer.NextUpdate)
                continue;

            if (!CanView(pda, viewer.Actor))
            {
                _viewers.Remove(pda);
                continue;
            }

            viewer.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(2);
            var state = GetState(pda, viewer.Actor);
            if (!changed && viewer.Last is { } last && last.OwnerId == state.OwnerId &&
                (state.OwnerId != 0 || state.Status == last.Status) &&
                last.OwnerName == state.OwnerName && last.Balance == state.Balance && last.Salary == state.Salary &&
                Math.Abs(last.RemainingSeconds - state.RemainingSeconds) < 60 &&
                last.Contacts.SequenceEqual(state.Contacts) && last.History.SequenceEqual(state.History))
                continue;

            Publish(pda, viewer, state);
        }
    }
}
