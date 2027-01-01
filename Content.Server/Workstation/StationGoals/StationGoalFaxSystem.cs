using System.Linq;
using Content.Server.Fax;
using Content.Server.Station.Systems;
using Content.Shared.Emag.Systems;
using Content.Shared.Fax.Components;
using Content.Shared.GameTicking;
using Content.Shared.Paper;
using Content.Shared.Station.Components;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.StationGoals;

/// <summary>Optional opt-in for additional command faxes, including map overrides.</summary>
[RegisterComponent]
public sealed partial class StationGoalReceiverComponent : Component;

/// <summary>Page counts for the current order, plus the number of eligible machines.</summary>
public readonly record struct FaxDeliveryStatus(int Queued, int Printed, int Missing, int Recipients);

public sealed partial class StationGoalFaxSystem : EntitySystem
{
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private FaxSystem _fax = default!;
    [Dependency] private EmagSystem _emag = default!;

    private static readonly EntProtoId CaptainFax = "FaxMachineCaptain";
    private readonly Dictionary<EntityUid, Delivery> _deliveries = new();

    private sealed class Delivery(int pageCount)
    {
        public readonly int PageCount = pageCount;
        public readonly Dictionary<EntityUid, List<Page>> Copies = new();
    }

    private sealed class Page(FaxPrintout job)
    {
        public readonly FaxPrintout Job = job;
        public bool Printed;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FaxMachineComponent, FaxPrintAttemptEvent>(OnPrintAttempt);
        SubscribeLocalEvent<FaxMachineComponent, FaxPrintedEvent>(OnPrinted);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRestart);
    }

    // Neither the editable fax name nor its nuclear code / admin notification flags are an address.
    private bool IsRecipient(EntityUid uid, EntityUid station)
    {
        return (MetaData(uid).EntityPrototype?.ID == CaptainFax.Id || HasComp<StationGoalReceiverComponent>(uid))
            && !_emag.CheckFlag(uid, EmagType.Interaction)
            && _stations.GetOwningStation(uid) == station;
    }

    /// <summary>
    /// Accept an order once per device. A retry can reach a replacement device.
    /// Explicit reprints never duplicate a batch that is still in the queue, even during a power cut.
    /// The caller must clear the previous order before issuing a different one.
    /// </summary>
    public int Deliver(EntityUid station, IReadOnlyList<string> pages, bool reprint = false)
    {
        if (pages.Count == 0 || !HasComp<StationDataComponent>(station))
            return 0;

        if (!_deliveries.TryGetValue(station, out var delivery))
            _deliveries.Add(station, delivery = new Delivery(pages.Count));

        var recipients = 0;
        var query = EntityQueryEnumerator<FaxMachineComponent>();
        while (query.MoveNext(out var uid, out var fax))
        {
            if (!IsRecipient(uid, station))
                continue;

            recipients++;
            if (delivery.Copies.TryGetValue(uid, out var existing)
                && (existing.Any(page => fax.PrintingQueue.Contains(page.Job))
                    || !reprint && existing.All(page => page.Printed)))
                continue;

            var copy = new List<Page>(pages.Count);
            delivery.Copies[uid] = copy;
            for (var index = 0; index < pages.Count; index++)
            {
                // A failed job after a partial print must not cause an automatic retry of previous sheets.
                if (!reprint && existing != null && index < existing.Count && existing[index].Printed)
                {
                    copy.Add(existing[index]);
                    continue;
                }

                var label = pages.Count > 1
                    ? Loc.GetString("ws-station-goal-page", ("page", index + 1), ("total", pages.Count))
                    : null;
                var job = new FaxPrintout(
                    pages[index],
                    Loc.GetString("ws-station-goal-paper"),
                    label,
                    fax.PrintPaperId.Id,
                    "paper_stamp-centcom",
                    [new StampDisplayInfo
                    {
                        StampedName = "stamp-component-stamped-name-centcom",
                        StampedColor = Color.FromHex("#006600"),
                    }],
                    locked: true,
                    senderFaxName: Loc.GetString("ws-station-goal-sender"));
                copy.Add(new Page(job));
                _fax.Receive(uid, job, component: fax);
            }
        }

        return recipients;
    }

    public FaxDeliveryStatus GetStatus(EntityUid station)
    {
        if (!_deliveries.TryGetValue(station, out var delivery))
            return default;

        var queued = 0;
        var printed = 0;
        var missing = delivery.Copies.Count == 0 ? delivery.PageCount : 0;
        var recipients = 0;
        var query = EntityQueryEnumerator<FaxMachineComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (IsRecipient(uid, station))
                recipients++;
        }

        foreach (var (uid, pages) in delivery.Copies)
        {
            var eligible = TryComp<FaxMachineComponent>(uid, out var fax) && IsRecipient(uid, station);
            foreach (var page in pages)
            {
                if (page.Printed)
                    printed++;
                else if (eligible && fax!.PrintingQueue.Contains(page.Job))
                    queued++;
                else
                    missing++;
            }
        }

        return new FaxDeliveryStatus(queued, printed, missing, recipients);
    }

    private void OnPrintAttempt(Entity<FaxMachineComponent> ent, ref FaxPrintAttemptEvent args)
    {
        // A powered-down machine may have been moved to a different station before it came back online.
        var job = args.Job;
        foreach (var (station, delivery) in _deliveries)
        {
            if (!delivery.Copies.TryGetValue(ent.Owner, out var pages) || !pages.Any(page => page.Job == job))
                continue;

            if (!IsRecipient(ent.Owner, station))
                args.Cancelled = true;
            return;
        }
    }

    private void OnPrinted(Entity<FaxMachineComponent> ent, ref FaxPrintedEvent args)
    {
        if (_stations.GetOwningStation(ent.Owner) is not { } station ||
            !_deliveries.TryGetValue(station, out var delivery) ||
            !delivery.Copies.TryGetValue(ent.Owner, out var pages))
            return;

        foreach (var page in pages)
        {
            if (page.Job == args.Job)
                page.Printed = HasComp<PaperComponent>(args.Printed);
        }
    }

    public void Clear(EntityUid station)
    {
        if (!_deliveries.Remove(station, out var delivery))
            return;

        foreach (var (uid, pages) in delivery.Copies)
        {
            foreach (var page in pages)
            {
                if (!page.Printed)
                    _fax.CancelPrint(uid, page.Job);
            }
        }
    }

    private void OnRestart(RoundRestartCleanupEvent args)
    {
        foreach (var station in _deliveries.Keys.ToArray())
            Clear(station);
    }
}
