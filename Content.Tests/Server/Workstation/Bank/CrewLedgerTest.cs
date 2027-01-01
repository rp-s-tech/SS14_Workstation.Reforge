using System;
using Content.Server.Workstation.Bank;
using NUnit.Framework;
using Robust.Shared.Network;

namespace Content.Tests.Server.Workstation.Bank;

[TestFixture]
public sealed class CrewLedgerTest
{
    private static readonly CrewAccountId Alice = new(new NetUserId(Guid.NewGuid()), 0);
    private static readonly CrewAccountId Bob = new(new NetUserId(Guid.NewGuid()), 0);
    private static readonly CrewAccountId Alt = new(Alice.Owner, 1);

    private CrewLedger _ledger;

    [SetUp]
    public void SetUp()
    {
        _ledger = new CrewLedger();
    }

    private void AssertBalance(CrewAccountId id, int expected)
    {
        Assert.That(_ledger.TryGetBalance(id, out var balance), Is.True, $"Missing account {id}");
        Assert.That(balance, Is.EqualTo(expected), $"Balance of {id}");
    }

    [Test]
    public void InvalidOpeningDoesNotCreateAnAccount()
    {
        var noOwner = new CrewAccountId(default, 1);
        var invalidSlot = new CrewAccountId(Alice.Owner, -1);
        Assert.That(_ledger.TryOpen(noOwner), Is.False);
        Assert.That(_ledger.TryOpen(invalidSlot), Is.False);
        Assert.That(_ledger.TryOpen(Alice, -1), Is.False);
        Assert.That(_ledger.TryGetBalance(noOwner, out _), Is.False);
        Assert.That(_ledger.TryGetBalance(invalidSlot, out _), Is.False);
        Assert.That(_ledger.TryGetBalance(Alice, out _), Is.False);
        Assert.That(_ledger.TryOpen(Alice), Is.True);
        AssertBalance(Alice, 0);
    }

    [Test]
    public void ReopeningCannotReplaceAnExistingBalance()
    {
        Assert.That(_ledger.TryOpen(Alice, 20), Is.True);
        Assert.That(_ledger.TrySalary(Alice, 5, "shift"), Is.True);
        Assert.That(_ledger.TryOpen(new CrewAccountId(Alice.Owner, 0), 100), Is.False);
        AssertBalance(Alice, 25);
        Assert.That(_ledger.TrySalary(Alice, 5, "shift"), Is.False);
    }

    [Test]
    public void PaymentIdsAreScopedByOwnerSlotAndOperation()
    {
        Assert.That(_ledger.TryOpen(Alice), Is.True);
        Assert.That(_ledger.TryOpen(Alt), Is.True);
        Assert.That(_ledger.TryOpen(Bob), Is.True);

        Assert.That(_ledger.TrySalary(Alice, 10, "1"), Is.True);
        Assert.That(_ledger.TrySalary(Alice, 20, "1"), Is.False);
        Assert.That(_ledger.TrySalary(Alt, 30, "1"), Is.True);
        Assert.That(_ledger.TrySalary(Bob, 40, "1"), Is.True);
        Assert.That(_ledger.TryBonus(Alice, 5, "1"), Is.True);
        Assert.That(_ledger.TryBonus(Alice, 5, "1"), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 4, "1"), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 4, "1"), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Alt, 1, "1"), Is.False);
        Assert.That(_ledger.TryTransfer(Bob, Alice, 1, "1"), Is.True);
        Assert.That(_ledger.TrySalary(Alice, 10, "2"), Is.True);

        AssertBalance(Alice, 22);
        AssertBalance(Alt, 30);
        AssertBalance(Bob, 43);
    }

    [TestCase(0, "zero")]
    [TestCase(-1, "negative")]
    [TestCase(int.MinValue, "min")]
    [TestCase(1, null)]
    [TestCase(1, "")]
    [TestCase(1, " \t")]
    public void InvalidPaymentsLeaveBothBalancesUnchanged(int amount, string paymentId)
    {
        Assert.That(_ledger.TryOpen(Alice, 10), Is.True);
        Assert.That(_ledger.TryOpen(Bob, 5), Is.True);
        Assert.That(_ledger.TrySalary(Alice, amount, paymentId), Is.False);
        Assert.That(_ledger.TryBonus(Alice, amount, paymentId), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Bob, amount, paymentId), Is.False);
        AssertBalance(Alice, 10);
        AssertBalance(Bob, 5);
    }

    [Test]
    public void MissingAccountsAreNeverCreatedByPaymentsAndRetriesCanSucceed()
    {
        Assert.That(_ledger.TrySalary(Alice, 3, "salary"), Is.False);
        Assert.That(_ledger.TryBonus(Alice, 2, "bonus"), Is.False);
        Assert.That(_ledger.TryGetBalance(Alice, out _), Is.False);
        Assert.That(_ledger.TryOpen(Alice), Is.True);
        Assert.That(_ledger.TrySalary(Alice, 3, "salary"), Is.True);
        Assert.That(_ledger.TryBonus(Alice, 2, "bonus"), Is.True);

        Assert.That(_ledger.TryTransfer(Bob, Alice, 1, "incoming"), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 5, "outgoing"), Is.False);
        Assert.That(_ledger.TryGetBalance(Bob, out _), Is.False);
        AssertBalance(Alice, 5);
        Assert.That(_ledger.TryOpen(Bob), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 5, "outgoing"), Is.True);
        AssertBalance(Alice, 0);
        AssertBalance(Bob, 5);
    }

    [Test]
    public void FailedTransfersPreserveFundsAndAllowRetry()
    {
        Assert.That(_ledger.TryOpen(Alice, 5), Is.True);
        Assert.That(_ledger.TryOpen(Bob, 1), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Alice, 5, "order"), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 6, "order"), Is.False);
        AssertBalance(Alice, 5);
        AssertBalance(Bob, 1);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 5, "order"), Is.True);
        AssertBalance(Alice, 0);
        AssertBalance(Bob, 6);
    }

    [Test]
    public void OverflowIsRejectedBeforeDebitingOrRecordingPayment()
    {
        Assert.That(_ledger.TryOpen(Alice, 2), Is.True);
        Assert.That(_ledger.TryOpen(Bob, int.MaxValue - 1), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 2, "transfer"), Is.False);
        Assert.That(_ledger.TrySalary(Bob, 2, "salary"), Is.False);
        Assert.That(_ledger.TryBonus(Bob, 2, "bonus"), Is.False);
        AssertBalance(Alice, 2);
        AssertBalance(Bob, int.MaxValue - 1);

        Assert.That(_ledger.TryTransfer(Bob, Alice, 5, "withdraw"), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 2, "transfer"), Is.True);
        Assert.That(_ledger.TrySalary(Bob, 2, "salary"), Is.True);
        Assert.That(_ledger.TryBonus(Bob, 2, "bonus"), Is.True);
        AssertBalance(Alice, 5);
        AssertBalance(Bob, int.MaxValue);
    }

    [Test]
    public void StatementsContainOnlyCommittedEntriesWithSignedAmountsAndRunningBalances()
    {
        Assert.That(_ledger.GetStatement(Alice), Is.Empty);
        Assert.That(_ledger.TryOpen(Alice, 10), Is.True);
        Assert.That(_ledger.TryOpen(Bob), Is.True);
        Assert.That(_ledger.GetStatement(Bob), Is.Empty);
        Assert.That(_ledger.TrySalary(Alice, 5, "salary"), Is.True);
        Assert.That(_ledger.TryBonus(Alice, 2, "bonus"), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 18, "failed"), Is.False);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 8, "order"), Is.True);
        Assert.That(_ledger.TryTransfer(Alice, Bob, 8, "order"), Is.False);

        Assert.That(_ledger.GetStatement(Alice), Is.EqualTo(new CrewLedgerEntry[]
        {
            new(CrewPaymentKind.Opening, 10, 10, string.Empty, null),
            new(CrewPaymentKind.Salary, 5, 15, "salary", null),
            new(CrewPaymentKind.Bonus, 2, 17, "bonus", null),
            new(CrewPaymentKind.Transfer, -8, 9, "order", Bob),
        }));
        Assert.That(_ledger.GetStatement(Bob), Is.EqualTo(new CrewLedgerEntry[]
        {
            new(CrewPaymentKind.Transfer, 8, 8, "order", Alice),
        }));
    }

    [Test]
    public void ClearingTheLedgerResetsAccountsAndPaymentHistory()
    {
        for (var round = 0; round < 2; round++)
        {
            Assert.That(_ledger.TryOpen(Alice), Is.True);
            Assert.That(_ledger.TryOpen(Bob), Is.True);
            Assert.That(_ledger.TrySalary(Alice, 8, "salary"), Is.True);
            Assert.That(_ledger.TryBonus(Alice, 2, "bonus"), Is.True);
            Assert.That(_ledger.TryTransfer(Alice, Bob, 3, "transfer"), Is.True);
            AssertBalance(Alice, 7);
            AssertBalance(Bob, 3);

            _ledger.Clear();
            Assert.That(_ledger.TryGetBalance(Alice, out _), Is.False);
            Assert.That(_ledger.TryGetBalance(Bob, out _), Is.False);
            Assert.That(_ledger.GetStatement(Alice), Is.Empty);
            Assert.That(_ledger.GetStatement(Bob), Is.Empty);
        }
    }
}
