using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Fax;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.DeviceNetwork.Systems;
using Content.Shared.Fax;
using Content.Shared.Fax.Components;
using Content.Shared.GameTicking;
using Content.Shared.Paper;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class StationReportTest : GameTest
{
    [TestPrototypes]
    private const string Prototypes = """
        - type: entity
          id: TestReportStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        - type: entity
          id: TestReportCaptain
          name: Taylor
        - type: entity
          id: TestReportOfficer
          name: Morgan
        """;

    private EntityUid BridgeFax(EntityUid station)
    {
        var uid = SSpawnAtPosition("FaxMachineCaptain", TestMap!.GridCoords);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(uid);
        Server.System<ServerStationSystem>().SetStation((uid, tracker), station);
        return uid;
    }

    private void Print(EntityUid uid)
    {
        var printer = Server.System<FaxSystem>();
        printer.Update(0f);
        printer.Update(SComp<FaxMachineComponent>(uid).PrintingTime);
    }

    private PaperComponent Printed(FaxPrintout job) =>
        SEntMan.EntityQuery<PaperComponent>().Single(p => p.Content == job.Content);

    [Test]
    public async Task ReportsBelongToOneStationAndOneIssuedOrder()
    {
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestReportStation");
            var other = SSpawn("TestReportStation");
            var captain = SSpawn("TestReportCaptain");
            var officer = SSpawn("TestReportOfficer");
            const string text = "Зоопарк построен.";
            Assert.That(goals.TrySubmitReport(station, captain, text), Is.False);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.SendGoal(other, "StationGoalZoo"), Is.True);
            var order = goals.GetCurrentOrderId(station);
            Assert.That(order, Is.Not.EqualTo(goals.GetCurrentOrderId(other)));
            Assert.That(goals.TrySubmitReport(station, captain, "   "), Is.False);
            Assert.That(goals.TrySubmitReport(station, captain, new string('x', 513)), Is.False);
            Assert.That(goals.TrySubmitReport(station, captain, text, order), Is.True);
            Assert.That(goals.TrySubmitReport(station, captain, "Второе сообщение без паузы"), Is.False);
            // Same signature, different actor. Cooldown alone cannot reject this duplicate.
            Assert.That(goals.TrySubmitReport(station, SSpawn("TestReportCaptain"), $" {text} "), Is.False);
            var report = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Report);
            Assert.That(report.OrderId, Is.EqualTo(order));
            Assert.That(report.Text, Is.EqualTo(text));
            Assert.That(report.Signature, Does.Contain("Taylor"));
            Assert.That(goals.GetHistory(other).Any(e => e.Kind == StationGoalEntryKind.Report), Is.False);
            Assert.That(goals.TryReply(other, officer, report.Id, "Ошибка адреса"), Is.False);
            Assert.That(goals.TryReprintDocument(other, officer, report.Id), Is.False);

            // Reusing the same goal ID must not re-open a report from the cancelled order.
            Assert.That(goals.DisableGoal(station), Is.True);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.GetHistory(station).Any(e => e.Id == report.Id), Is.True);
            Assert.That(goals.TrySubmitReport(station, captain, "Устаревший отчёт", order), Is.False);
            Assert.That(goals.TryRequestForm(station, captain, order), Is.False);
            Assert.That(goals.TryReply(station, officer, report.Id, "Устаревший ответ"), Is.False);
            Assert.That(goals.TryReprintDocument(station, captain, report.Id), Is.False);
            Assert.That(goals.TrySubmitReport(station, captain, text, goals.GetCurrentOrderId(station)), Is.True);
            SEntMan.DeleteEntity(station);
            Assert.That(goals.GetHistory(station), Is.Empty);
            Assert.That(goals.GetHistory(other), Is.Not.Empty);
        });
    }

    [Test]
    public async Task MissingCentcommCanReceiveTheOriginalSignedReportAfterReprint()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var delivery = Server.System<StationGoalFaxSystem>();
            var station = SSpawn("TestReportStation");
            var captain = SSpawn("TestReportCaptain");
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            var bridge = BridgeFax(station);
            var central = SSpawnAtPosition("FaxMachineCentcom", TestMap!.GridCoords);
            var queue = SComp<FaxMachineComponent>(central).PrintingQueue;
            var power = SComp<ApcPowerReceiverComponent>(central);
            power.Powered = false;
            Assert.That(goals.TrySubmitReport(station, captain, "Доставлены две лисы."), Is.True);
            var report = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Report);
            Assert.That(delivery.GetDocumentStatus(station, report.Id), Is.EqualTo(new FaxDeliveryStatus(0, 0, 1, 0)));
            Assert.That(queue, Is.Empty, "A machine with the right prototype on an unrelated grid is not CentCom.");

            var destination = SEntMan.EnsureComponent<StationCentcommComponent>(station);
            destination.MapEntity = TestMap.MapUid;
            destination.Entity = TestMap.Grid.Owner;
            try
            {
                Assert.That(goals.TryReprintDocument(station, captain, report.Id), Is.True);
                var job = queue.Single();
                delivery.DeliverDocument(station, report, reprint: true);
                Print(central);
                Assert.That(queue.Single(), Is.SameAs(job));
                Assert.That(delivery.GetDocumentStatus(station, report.Id), Is.EqualTo(new FaxDeliveryStatus(1, 0, 0, 1)));
                Assert.That(SComp<FaxMachineComponent>(bridge).PrintingQueue, Is.Empty);
                power.Powered = true;
                Print(central);
                Assert.That(delivery.GetDocumentStatus(station, report.Id), Is.EqualTo(new FaxDeliveryStatus(0, 1, 0, 1)));
                var paper = Printed(job);
                Assert.That(paper.Content, Does.Contain(report.Text).And.Contain("Taylor"));
                Assert.That(paper.EditingDisabled, Is.True);
                Assert.That(paper.StampState, Is.EqualTo("paper_stamp-cap"));
                Assert.That(paper.StampedBy, Is.Not.Empty);
                Assert.That(goals.GetHistory(station).Count(e => e.Kind == StationGoalEntryKind.Report), Is.EqualTo(1));
                Assert.That(goals.GetHistory(station).Count(e =>
                    e.Kind == StationGoalEntryKind.Printed && e.ReportId == report.Id), Is.EqualTo(1));
            }
            finally
            {
                // The fixture owns this grid. Do not let CentCom shutdown delete it.
                destination.Entity = null;
                destination.MapEntity = null;
            }
        });
    }

    [Test]
    public async Task DirectedFaxIsRecordedAsMailAndCannotReceiveAnOfficialReply()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestReportStation");
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            var bridge = BridgeFax(station);
            var central = SSpawnAtPosition("FaxMachineCentcom", TestMap!.GridCoords);
            SComp<ApcPowerReceiverComponent>(bridge).Powered = true;
            SComp<ApcPowerReceiverComponent>(central).Powered = true;
            SComp<FaxMachineComponent>(bridge).FaxName = "Bridge";
            var destination = SEntMan.EnsureComponent<StationCentcommComponent>(station);
            destination.MapEntity = TestMap.MapUid;
            destination.Entity = TestMap.Grid.Owner;
            try
            {
                var address = SComp<DeviceNetworkComponent>(central).Address;
                var payload = new FaxPrintPayload
                {
                    Data = new FaxPrintout("[bold]Служебная записка[/bold]", "Memo", senderFaxName: "Captain"),
                };
                Assert.That(Server.System<DeviceNetworkSystem>().SendPacket(bridge, address, ref payload), Is.True);
                Assert.That(SComp<FaxMachineComponent>(central).PrintingQueue.Single(), Is.SameAs(payload.Data));
                var mail = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.IncomingFax);
                Assert.That(mail.Text, Is.EqualTo("Служебная записка"));
                Assert.That(mail.Signature, Is.EqualTo("Bridge"));
                Assert.That(goals.GetHistory(station).Any(e => e.Kind == StationGoalEntryKind.Report), Is.False);
                Assert.That(goals.TryReply(station, SSpawn("TestReportOfficer"), mail.Id, "Ответ"), Is.False);
            }
            finally
            {
                destination.Entity = null;
                destination.MapEntity = null;
            }
        });
    }

    [Test]
    public async Task FormIsEditableReplyIsSealedAndCleanupPreservesUnrelatedPrintJobs()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var station = SSpawn("TestReportStation");
            var other = SSpawn("TestReportStation");
            var captain = SSpawn("TestReportCaptain");
            var officer = SSpawn("TestReportOfficer");
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            var bridge = BridgeFax(station);
            var foreign = BridgeFax(other);
            var queue = SComp<FaxMachineComponent>(bridge).PrintingQueue;
            SComp<ApcPowerReceiverComponent>(bridge).Powered = true;
            Assert.That(goals.TryRequestForm(station, captain), Is.True);
            var form = queue.Single();
            Print(bridge);
            var blank = Printed(form);
            Assert.That(blank.EditingDisabled, Is.False);
            Assert.That(blank.StampedBy, Is.Empty);

            Assert.That(goals.TrySubmitReport(station, captain, "Вольер готов."), Is.True);
            var report = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Report);
            Assert.That(goals.TryReply(station, officer, report.Id, "Отчёт принят."), Is.True);
            Assert.That(goals.TryReply(station, SSpawn("TestReportOfficer"), report.Id, "Повтор."), Is.False);
            var reply = goals.GetHistory(station).Single(e => e.Kind == StationGoalEntryKind.Reply);
            Assert.That(reply.ReportId, Is.EqualTo(report.Id));
            var job = queue.Single();
            Print(bridge);
            var paper = Printed(job);
            Assert.That(paper.Content, Does.Contain("Отчёт принят.").And.Contain("Morgan"));
            Assert.That(paper.EditingDisabled, Is.True);
            Assert.That(paper.StampState, Is.EqualTo("paper_stamp-centcom"));
            Assert.That(paper.StampedBy, Is.Not.Empty);
            Assert.That(SComp<FaxMachineComponent>(foreign).PrintingQueue, Is.Empty);

            var unrelated = new FaxPrintout("Unrelated", "Memo");
            queue.Enqueue(unrelated);
            Assert.That(goals.TryReprintDocument(station, officer, reply.Id), Is.True);
            Assert.That(queue.Count, Is.EqualTo(2));
            SEntMan.EventBus.RaiseEvent(Robust.Shared.GameObjects.EventSource.Local, new RoundRestartCleanupEvent());
            Assert.That(queue.Single(), Is.SameAs(unrelated));
            Assert.That(goals.GetHistory(station), Is.Empty);
            Assert.That(goals.TryGetGoal(station, out _, out _, out _), Is.False);
        });
    }
}
