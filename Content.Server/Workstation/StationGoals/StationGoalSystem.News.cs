using Content.Server.MassMedia.Systems;
using Content.Shared.MassMedia.Components;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.StationGoals;

public sealed partial class StationGoalSystem
{
    [Dependency] private NewsSystem _news = default!;

    // Called only on issue, never on a fax retry or reprint. Pages, signatures
    // and incoming reports are restricted to command and must not reach PDAs.
    private void PublishGoalNews(EntityUid station, StationGoalPrototype goal)
    {
        PublishBulletin(station,
            Loc.GetString("ws-station-news-order"),
            Loc.GetString("ws-station-goal-sender"),
            Loc.GetString(goal.Announcement, ("station", Name(station))));
    }

    /// <summary>Publish plain text after the console has authenticated the operator.</summary>
    public bool TryPublishNews(EntityUid station, string author, string message)
    {
        if (string.IsNullOrWhiteSpace(author) || string.IsNullOrWhiteSpace(message) || message.Length > 1000)
            return false;

        return PublishBulletin(station,
            Loc.GetString("ws-station-news-bulletin"),
            Loc.GetString("ws-station-news-author", ("name", author.Trim())),
            message.Trim());
    }

    private bool PublishBulletin(EntityUid station, string title, string author, string message)
    {
        if (!IsEligibleStation(station) || _stations.GetOwningStation(station) != station)
            return false;

        // A station does not need a news writer or a live operator to receive orders.
        EnsureComp<StationNewsComponent>(station);
        return _news.TryAddNews(station, title, FormattedMessage.EscapeText(message), out _,
            FormattedMessage.EscapeText(author), stationOnly: true);
    }
}
