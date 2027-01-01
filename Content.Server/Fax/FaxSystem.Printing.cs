using Content.Shared.Fax.Components;

namespace Content.Server.Fax;

public sealed partial class FaxSystem
{
    /// <summary>
    /// Withdraw one server-issued job by identity. User copies and ordinary messages keep their order.
    /// </summary>
    public void CancelPrint(EntityUid uid, FaxPrintout printout)
    {
        if (!TryComp<FaxMachineComponent>(uid, out var fax) || !fax.PrintingQueue.Contains(printout))
            return;

        var queue = fax.PrintingQueue;
        var active = queue.Peek() == printout;
        for (var remaining = queue.Count; remaining > 0; remaining--)
        {
            var job = queue.Dequeue();
            if (job != printout)
                queue.Enqueue(job);
        }

        if (active)
        {
            fax.PrintingTimeRemaining = 0;
            UpdateAppearance(uid, fax);
        }
    }
}

/// <summary>Raised after dequeue, while delivery to this device can still be vetoed.</summary>
[ByRefEvent]
public record struct FaxPrintAttemptEvent(FaxPrintout Job)
{
    public bool Cancelled;
}

/// <summary>Raised once a printout has been physically created and stamped.</summary>
[ByRefEvent]
public readonly record struct FaxPrintedEvent(FaxPrintout Job, EntityUid Printed);

/// <summary>Raised after a directed network fax is accepted, excluding local copies and generated mail.</summary>
[ByRefEvent]
public readonly record struct FaxReceivedEvent(FaxPrintout Job, EntityUid Sender);
