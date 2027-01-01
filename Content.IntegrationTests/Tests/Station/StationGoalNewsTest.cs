using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Station.Systems;
using Content.Server.Workstation.StationGoals;
using Content.Shared.CartridgeLoader;
using Content.Shared.MassMedia.Components;
using Content.Shared.Station.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests.Station;

public sealed partial class StationGoalNewsTest : GameTest
{
    [TestPrototypes]
    private const string Station = """
        - type: entity
          id: TestStationGoalNewsStation
          name: Atlas
          parent: [BaseStation, BaseStationJobsSpawning, BaseStationAllEventsEligible]
        """;

    private sealed partial class NewsNotificationTestSystem : EntitySystem
    {
        public int Count;
        public EntityUid Recipient;

        public override void Initialize()
        {
            base.Initialize();
            SubscribeLocalEvent<StationTrackerComponent, CartridgeLoaderNotificationSentEvent>(OnNotification);
        }

        private void OnNotification(Entity<StationTrackerComponent> ent, ref CartridgeLoaderNotificationSentEvent args)
        {
            Count++;
            Recipient = ent.Owner;
        }
    }

    [Test]
    public async Task OrderAndOperatorNewsStayOnTheSelectedStation()
    {
        await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var goals = Server.System<StationGoalSystem>();
            var notifications = Server.System<NewsNotificationTestSystem>();
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var station = SSpawn("TestStationGoalNewsStation");
            var other = SSpawn("TestStationGoalNewsStation");
            var localPda = SpawnPda(station);
            var remotePda = SpawnPda(other);
            var otherFeed = SEntMan.EnsureComponent<StationNewsComponent>(other).Articles;
            notifications.Count = 0;

            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.SendGoal(station, "StationGoalZoo"), Is.True);
            Assert.That(goals.ReprintGoal(station), Is.True);
            var feed = SComp<StationNewsComponent>(station).Articles;
            var order = feed.Single();
            Assert.That(order.Content, Is.EqualTo(loc.GetString("ws-station-goal-zoo-announcement")));
            Assert.That(order.StationOnly, Is.True);
            Assert.That(otherFeed, Is.Empty);
            Assert.That(notifications.Count, Is.EqualTo(1));
            Assert.That(notifications.Recipient, Is.EqualTo(localPda));

            const string text = "[bold]Test[/bold]";
            Assert.That(goals.TryPublishNews(localPda, "Officer", text), Is.False);
            Assert.That(goals.TryPublishNews(other, " ", text), Is.False);
            Assert.That(goals.TryPublishNews(other, "Officer", " "), Is.False);
            Assert.That(goals.TryPublishNews(other, "Officer", new string('x', 1001)), Is.False);
            Assert.That(goals.TryPublishNews(other, "Officer", text), Is.True);
            var bulletin = otherFeed.Single();
            Assert.That(bulletin.Content, Is.EqualTo(FormattedMessage.EscapeText(text)));
            Assert.That(bulletin.Author, Does.Contain("Officer"));
            Assert.That(bulletin.StationOnly, Is.True);
            Assert.That(feed, Has.Count.EqualTo(1));
            Assert.That(notifications.Count, Is.EqualTo(2));
            Assert.That(notifications.Recipient, Is.EqualTo(remotePda));
        });
    }

    private EntityUid SpawnPda(EntityUid station)
    {
        var pda = SSpawnAtPosition("PassengerPDA", TestMap!.GridCoords);
        var tracker = SEntMan.EnsureComponent<StationTrackerComponent>(pda);
        Server.System<ServerStationSystem>().SetStation((pda, tracker), station);
        return pda;
    }
}
