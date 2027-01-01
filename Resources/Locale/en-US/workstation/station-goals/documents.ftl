ws-goal-fax-copy-title = Copy of Central Command order
ws-goal-fax-form-title = Station goal report form
ws-goal-fax-report-title = Station goal report
ws-goal-fax-reply-title = Central Command response to station report

ws-goal-fax-form =
    To Central Command
    Station: { $station }
    Report on order no. { $order }

    Shift goal:

    Work completed:

    Results and remarks:

    Position, name and signature:

ws-goal-fax-report =
    To Central Command
    Station: { $station }
    Report no. { $report } on order no. { $order }

    { $body }

    Signed by: { $signature }

ws-goal-fax-reply =
    To station command, { $station }
    Central Command response to report no. { $report } on order no. { $order }

    { $body }

    Signed by: { $signature }
