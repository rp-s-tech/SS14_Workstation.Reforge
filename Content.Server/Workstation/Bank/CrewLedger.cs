using Robust.Shared.Network;

namespace Content.Server.Workstation.Bank;

public readonly record struct CrewAccountId(NetUserId Owner, int Slot);

public enum CrewPaymentKind
{
    Opening,
    Salary,
    Bonus,
    Transfer,
}

/// <summary>Amount is signed. Balance is the balance after posting.</summary>
public readonly record struct CrewLedgerEntry(
    CrewPaymentKind Kind,
    int Amount,
    int Balance,
    string PaymentId,
    CrewAccountId? Counterparty);

/// <summary>
/// Personal accounts for one round, accessed on the server game thread.
/// A successful payment consumes its ID for the initiating account and payment kind.
/// Receiving a transfer does not consume any of the recipient's outgoing IDs.
/// </summary>
public sealed class CrewLedger
{
    private readonly Dictionary<CrewAccountId, Account> _accounts = new();

    public bool TryOpen(CrewAccountId id, int initialBalance = 0)
    {
        if (id.Owner.Equals(default(NetUserId)) || id.Slot < 0 || initialBalance < 0)
            return false;

        var account = new Account();
        if (!_accounts.TryAdd(id, account))
            return false;

        if (initialBalance > 0)
            account.Post(CrewPaymentKind.Opening, initialBalance, string.Empty);

        return true;
    }

    public bool TryGetBalance(CrewAccountId id, out int balance)
    {
        balance = 0;
        if (!_accounts.TryGetValue(id, out var account))
            return false;

        balance = account.Balance;
        return true;
    }

    /// <summary>Read-only statement in posting order, oldest first.</summary>
    public IReadOnlyList<CrewLedgerEntry> GetStatement(CrewAccountId id)
        => _accounts.TryGetValue(id, out var account) ? account.Entries.AsReadOnly() : Array.Empty<CrewLedgerEntry>();

    public bool TrySalary(CrewAccountId id, int amount, string paymentId)
        => TryCredit(id, CrewPaymentKind.Salary, amount, paymentId);

    public bool TryBonus(CrewAccountId id, int amount, string paymentId)
        => TryCredit(id, CrewPaymentKind.Bonus, amount, paymentId);

    private bool TryCredit(CrewAccountId id, CrewPaymentKind kind, int amount, string paymentId)
    {
        if (!_accounts.TryGetValue(id, out var account) ||
            !account.CanReceive(amount) ||
            !account.TryClaim(kind, paymentId))
            return false;

        account.Post(kind, amount, paymentId);
        return true;
    }

    public bool TryTransfer(CrewAccountId from, CrewAccountId to, int amount, string paymentId)
    {
        if (from == to ||
            !_accounts.TryGetValue(from, out var sender) ||
            !_accounts.TryGetValue(to, out var recipient) ||
            sender.Balance < amount ||
            !recipient.CanReceive(amount) ||
            !sender.TryClaim(CrewPaymentKind.Transfer, paymentId))
            return false;

        sender.Post(CrewPaymentKind.Transfer, -amount, paymentId, to);
        recipient.Post(CrewPaymentKind.Transfer, amount, paymentId, from);
        return true;
    }

    public void Clear() => _accounts.Clear();

    private sealed class Account
    {
        private readonly HashSet<(CrewPaymentKind Kind, string Id)> _payments = new();
        public readonly List<CrewLedgerEntry> Entries = new();
        public int Balance { get; private set; }

        public bool CanReceive(int amount) => amount > 0 && amount <= int.MaxValue - Balance;

        public bool TryClaim(CrewPaymentKind kind, string paymentId)
            => !string.IsNullOrWhiteSpace(paymentId) && _payments.Add((kind, paymentId));

        public void Post(CrewPaymentKind kind, int amount, string paymentId, CrewAccountId? counterparty = null)
        {
            Balance += amount;
            Entries.Add(new CrewLedgerEntry(kind, amount, Balance, paymentId, counterparty));
        }
    }
}
