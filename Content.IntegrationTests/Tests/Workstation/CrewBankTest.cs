#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Access.Systems;
using Content.Server.GameTicking;
using Content.Server.Workstation.Bank;
using Content.Server.Workstation.CrewBank;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Inventory;
using Content.Shared.PDA;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class CrewBankTest : GameTest
{
    public override PoolSettings PoolSettings => new() { InLobby = true, Dirty = true };

    private async Task StartRound()
    {
        await Server.WaitPost(() =>
        {
            Server.CfgMan.SetCVar(CrewBankCVars.InitialBalance, 100);
            Server.CfgMan.SetCVar(CrewBankCVars.SalaryInterval, 4);
            var ticker = Server.System<ServerGameTicker>();
            ticker.ToggleReadyAll(true);
            ticker.StartRound();
        });
        await RunTicksSync(10);
    }

    private EntityUid Pda(EntityUid actor)
    {
        Assert.That(Server.System<InventorySystem>().TryGetSlotEntity(actor, "id", out var pda), Is.True);
        return pda!.Value;
    }

    [Test]
    public async Task TransfersRequireBothTheOwnerAndTheIssuedCard()
    {
        var recipient = (await Server.AddDummySessions(1)).Single();
        await RunTicksSync(5);
        await StartRound();

        await Server.WaitAssertion(() =>
        {
            var bank = Server.System<CrewBankCartridgeSystem>();
            var sender = ServerSession!.AttachedEntity!.Value;
            var receiver = recipient.AttachedEntity!.Value;
            var pda = Pda(sender);
            var other = Pda(receiver);
            var from = bank.GetState(pda, sender);
            var to = bank.GetState(other, receiver);
            Assert.That(from.OwnerId, Is.Positive);
            Assert.That(to.OwnerId, Is.Positive.And.Not.EqualTo(from.OwnerId));
            Assert.That(from.Contacts.Select(c => c.Id), Does.Contain(to.OwnerId));
            Assert.That(from.Balance, Is.EqualTo(100));
            Assert.That(to.Balance, Is.EqualTo(100));

            var denied = bank.GetState(pda, receiver);
            Assert.That(denied.OwnerId, Is.Zero);
            Assert.That(denied.Balance, Is.Zero);
            Assert.That(denied.History, Is.Empty);
            Assert.That(bank.TryTransfer(pda, receiver, from.OwnerId, to.OwnerId, 20), Is.False);
            Assert.That(bank.TryTransfer(pda, sender, to.OwnerId, from.OwnerId, 20), Is.False);
            Assert.That(bank.TryTransfer(pda, sender, from.OwnerId, to.OwnerId, 101), Is.False);

            var slots = Server.System<ItemSlotsSystem>();
            var slot = SComp<PdaComponent>(pda).IdSlot;
            var otherSlot = SComp<PdaComponent>(other).IdSlot;
            Assert.That(slots.TryEject(pda, slot, null, out var card), Is.True);
            Assert.That(bank.GetState(pda, sender).OwnerId, Is.Zero);
            Assert.That(slots.TryEject(other, otherSlot, null, out var otherCard), Is.True);
            Assert.That(slots.TryInsert(pda, slot, otherCard!.Value, null), Is.True);
            Assert.That(bank.GetState(pda, sender).OwnerId, Is.Zero);
            Assert.That(bank.TryTransfer(pda, sender, from.OwnerId, to.OwnerId, 20), Is.False);
            Assert.That(slots.TryEject(pda, slot, null, out _), Is.True);
            Assert.That(slots.TryInsert(other, otherSlot, otherCard.Value, null), Is.True);
            Assert.That(slots.TryInsert(pda, slot, card!.Value, null), Is.True);

            Assert.That(bank.TryTransfer(pda, sender, from.OwnerId, to.OwnerId, 20), Is.True);
            var sent = bank.GetState(pda, sender);
            var received = bank.GetState(other, receiver);
            Assert.That(sent.Balance, Is.EqualTo(80));
            Assert.That(received.Balance, Is.EqualTo(120));
            Assert.That(sent.History.Count(e => e.Amount == -20), Is.EqualTo(1));
            Assert.That(received.History.Count(e => e.Amount == 20), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RespawnReplacesTheCardAndRetainsTheBalance()
    {
        await StartRound();
        await Server.WaitAssertion(() =>
        {
            var ticker = Server.System<ServerGameTicker>();
            var payroll = Server.System<CrewBankSystem>();
            var session = ServerSession!;
            var first = session.AttachedEntity!.Value;
            var card = SComp<PdaComponent>(Pda(first)).ContainedId!.Value;
            Assert.That(payroll.TryGetAccount(first, out var owner), Is.True);
            Assert.That(payroll.TryGetDetails(owner, out _, out _, out var station), Is.True);
            Assert.That(payroll.Ledger.TryBonus(owner, 25, "before-respawn"), Is.True);

            ticker.Respawn(session);
            ticker.MakeJoinGame(session, station, "Passenger", silent: true);
            var second = session.AttachedEntity!.Value;
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(payroll.TryGetAccount(first, out _), Is.False);
            Assert.That(payroll.TryGetAccountForCard(card, out _), Is.False);
            Assert.That(payroll.TryGetAccount(second, out var current), Is.True);
            Assert.That(current, Is.EqualTo(owner));
            var state = Server.System<CrewBankCartridgeSystem>().GetState(Pda(second), second);
            Assert.That(state.Balance, Is.EqualTo(125));
            Assert.That(payroll.Ledger.GetStatement(owner).Count(e => e.Kind == CrewPaymentKind.Opening), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task SalaryUsesStationJobAndRoundRestartClearsAccounts()
    {
        await StartRound();
        var payroll = Server.System<CrewBankSystem>();
        var account = new CrewAccountId(ServerSession!.UserId, 0);
        var actor = ServerSession!.AttachedEntity!.Value;
        EntityUid card = default;
        await Server.WaitAssertion(() =>
        {
            Assert.That(payroll.TryGetAccount(actor, out var owner), Is.True);
            Assert.That(owner, Is.EqualTo(account));
            card = SComp<PdaComponent>(Pda(actor)).ContainedId!.Value;
            Assert.That(payroll.TryGetAccountForCard(card, out var linked), Is.True);
            Assert.That(linked, Is.EqualTo(account));
            var cards = Server.System<IdCardSystem>();
            Assert.That(cards.TryChangeFullName(card, "Тестовый сотрудник"), Is.True);
            Assert.That(cards.TryChangeJobTitle(card, "Капитан"), Is.True);
        });

        // A passenger with a custom title still has no salary.
        await RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(payroll.TryGetAccountForCard(card, out var linked), Is.True);
            Assert.That(linked, Is.EqualTo(account));
            Assert.That(payroll.Ledger.TryGetBalance(account, out var balance), Is.True);
            Assert.That(balance, Is.EqualTo(100));
            var records = Server.System<StationRecordsSystem>();
            var key = SComp<StationRecordKeyStorageComponent>(card).Key!.Value;
            Assert.That(records.TryGetRecord<GeneralStationRecord>(key, out var record), Is.True);
            Assert.That(record!.JobPrototype, Is.EqualTo("Passenger"));
            record.JobPrototype = "StationEngineer";
            records.Synchronize(key);
        });

        await RunSeconds(6);
        await Server.WaitAssertion(() =>
        {
            Assert.That(payroll.TryGetSalary(account, out var salary, out _), Is.True);
            Assert.That(salary, Is.EqualTo(1000));
            Assert.That(payroll.Ledger.TryGetBalance(account, out var balance), Is.True);
            Assert.That(balance, Is.EqualTo(1100));
            Assert.That(payroll.Ledger.GetStatement(account).Count(e => e.Kind == CrewPaymentKind.Salary), Is.EqualTo(1));
            Server.System<ServerGameTicker>().RestartRound();
            Assert.That(payroll.Ledger.TryGetBalance(account, out _), Is.False);
            Assert.That(payroll.Ledger.GetStatement(account), Is.Empty);
            Assert.That(payroll.TryGetAccountForCard(card, out _), Is.False);
        });
    }
}
