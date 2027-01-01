using System.Linq;
using Content.Server.Power.Components;
using Content.Server.Station.Systems;
using Content.Shared.Access.Components;
using Content.Shared.CartridgeLoader;
using Content.Shared.Containers;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.PDA;
using Content.Shared.Radio.Components;
using Content.Shared.Workstation.Messenger;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.Messenger;

/// <summary>
/// A mailbox belongs to the physical ID card on one station for one round.
/// Neither a PDA, a display name nor a network entity ID is an address.
/// </summary>
public sealed partial class MessengerSystem : EntitySystem
{
    [Dependency] private CartridgeLoaderSystem _loader = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ServerStationSystem _stations = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    private const int HistoryLimit = 40;
    private readonly Dictionary<EntityUid, Account> _cards = new();
    private readonly Dictionary<EntityUid, Viewer> _viewers = new();
    private int _nextNumber = 1001;

    private sealed class Account(string name)
    {
        public readonly string Name = name;
        public readonly Dictionary<EntityUid, Mailbox> Mailboxes = new();
        public TimeSpan NextSend;
    }

    private sealed class Mailbox(int number)
    {
        public readonly int Number = number;
        public readonly Queue<MessengerEntry> History = new();

        public void Add(MessengerEntry entry)
        {
            if (History.Count >= HistoryLimit)
                History.Dequeue();

            History.Enqueue(entry);
        }
    }

    private readonly record struct Address(EntityUid Pda, EntityUid Station, MapId Map,
        Account Account, Mailbox Box, string Job);

    private sealed class Viewer(EntityUid actor)
    {
        public readonly EntityUid Actor = actor;
        public EntityUid? Card;
        public MessengerUiState? Last;
        public TimeSpan NextUpdate;
        public TimeSpan NextRefresh;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PdaComponent, MapInitEvent>(OnPdaInit, after: new[] { typeof(ContainerFillSystem) });
        SubscribeLocalEvent<MessengerCartridgeComponent, CartridgeUiReadyEvent>(OnReady);
        SubscribeLocalEvent<MessengerCartridgeComponent, CartridgeMessageEvent>(OnMessage);
        SubscribeLocalEvent<IdCardComponent, EntityRenamedEvent>(OnCardRenamed);
        SubscribeLocalEvent<IdCardComponent, EntityTerminatingEvent>(OnCardTerminating);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _cards.Clear();
            _viewers.Clear();
        });
    }

    private void OnPdaInit(EntityUid uid, PdaComponent component, MapInitEvent args)
    {
        if (TryComp<CartridgeLoaderComponent>(uid, out var loader))
            _loader.InstallMessenger((uid, loader));
    }

    private void OnCardRenamed(Entity<IdCardComponent> ent, ref EntityRenamedEvent args)
    {
        // A job change also renames a card. Only reassigning it invalidates its addresses.
        if (_cards.TryGetValue(ent.Owner, out var account) && account.Name != ent.Comp.FullName)
            _cards.Remove(ent.Owner);
    }

    private void OnCardTerminating(Entity<IdCardComponent> ent, ref EntityTerminatingEvent args)
    {
        _cards.Remove(ent.Owner);
    }

    private bool TryAddress(EntityUid pda, out Address address)
    {
        address = default;
        if (!TryComp<PdaComponent>(pda, out var device) ||
            device.ContainedId is not { } card ||
            !TryComp<IdCardComponent>(card, out var id) ||
            string.IsNullOrWhiteSpace(id.FullName) ||
            _stations.GetOwningStation(pda) is not { } station ||
            !_loader.HasProgram<MessengerCartridgeComponent>(pda))
            return false;

        if (!_cards.TryGetValue(card, out var account) || account.Name != id.FullName)
            _cards[card] = account = new Account(id.FullName);

        if (!account.Mailboxes.TryGetValue(station, out var box))
            account.Mailboxes[station] = box = new Mailbox(_nextNumber++);

        address = new Address(pda, station, Transform(pda).MapID, account, box, id.LocalizedJobTitle ?? string.Empty);
        return true;
    }

    private bool HasCoverage(Address owner)
    {
        var servers = EntityQueryEnumerator<TelecomServerComponent, EncryptionKeyHolderComponent,
            ApcPowerReceiverComponent, TransformComponent>();
        while (servers.MoveNext(out var uid, out _, out var keys, out var power, out var transform))
        {
            if (power.Powered && transform.MapID == owner.Map && keys.Channels.Contains("Common") &&
                _stations.GetOwningStation(uid, transform) == owner.Station)
                return true;
        }

        return false;
    }

    public MessengerUiState GetState(EntityUid pda)
    {
        if (!TryAddress(pda, out var owner))
            return new MessengerUiState { Status = Loc.GetString("ws-messenger-server-no-account") };

        var state = new MessengerUiState
        {
            OwnerId = owner.Box.Number,
            OwnerName = owner.Account.Name,
            OwnerJob = owner.Job,
            Online = HasCoverage(owner),
            History = owner.Box.History.ToList(),
        };

        if (!state.Online)
        {
            state.Status = Loc.GetString("ws-messenger-server-offline");
            return state;
        }

        var devices = EntityQueryEnumerator<PdaComponent>();
        while (devices.MoveNext(out var uid, out var device))
        {
            if (uid == pda || device.ContainedId == null ||
                !TryAddress(uid, out var peer) || peer.Station != owner.Station || peer.Map != owner.Map)
                continue;

            state.Contacts.Add(new MessengerContact(peer.Box.Number, peer.Account.Name, peer.Job));
        }

        state.Contacts.Sort((a, b) =>
        {
            var order = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        });
        return state;
    }

    public bool TrySend(EntityUid pda, int ownerId, int recipientId, string text)
        => Send(pda, ownerId, recipientId, text) == null;

    private string? Send(EntityUid pda, int ownerId, int recipientId, string text)
    {
        if (text == null || text.Length > MessengerUiMessage.MaxLength ||
            string.IsNullOrWhiteSpace(text) || text.Any(char.IsControl))
            return "ws-messenger-server-invalid";

        if (!TryAddress(pda, out var owner) || owner.Box.Number != ownerId)
            return "ws-messenger-server-changed";

        if (_timing.CurTime < owner.Account.NextSend)
            return "ws-messenger-server-slow";

        if (!HasCoverage(owner))
            return "ws-messenger-server-offline";

        // Resolve the destination again at delivery time. A contact list is only a snapshot.
        var devices = EntityQueryEnumerator<PdaComponent>();
        while (devices.MoveNext(out var uid, out var device))
        {
            if (uid == pda || device.ContainedId == null ||
                !TryAddress(uid, out var peer) || peer.Box.Number != recipientId ||
                peer.Station != owner.Station || peer.Map != owner.Map || peer.Box == owner.Box)
                continue;

            owner.Account.NextSend = _timing.CurTime + TimeSpan.FromSeconds(2);
            var time = _timing.CurTime.ToString(@"hh\:mm");
            text = text.Trim();
            owner.Box.Add(new MessengerEntry(recipientId, peer.Account.Name, true, text, time));
            peer.Box.Add(new MessengerEntry(ownerId, owner.Account.Name, false, text, time));

            _loader.SendNotification(uid, Loc.GetString("ws-messenger-server-program"),
                Loc.GetString("ws-messenger-server-notification"));
            if (_viewers.TryGetValue(uid, out var viewer))
                UpdateViewer(uid, viewer, force: true);

            return null;
        }

        return "ws-messenger-server-unavailable";
    }

    private bool CanView(EntityUid pda, EntityUid actor)
    {
        return TryComp<CartridgeLoaderComponent>(pda, out var loader) &&
               HasComp<MessengerCartridgeComponent>(loader.ActiveProgram) &&
               _ui.IsUiOpen(pda, PdaUiKey.Key, actor) &&
               _interaction.InRangeAndAccessible(actor, pda);
    }

    private void OnReady(Entity<MessengerCartridgeComponent> ent, ref CartridgeUiReadyEvent args)
    {
        var pda = args.Loader.Owner;
        foreach (var actor in _ui.GetActors(pda, PdaUiKey.Key))
        {
            if (!CanView(pda, actor))
                continue;

            var viewer = new Viewer(actor);
            _viewers[pda] = viewer;
            Publish(pda, viewer, GetState(pda));
            break; // PDAs are single-user devices.
        }
    }

    private void OnMessage(Entity<MessengerCartridgeComponent> ent, ref CartridgeMessageEvent args)
    {
        if (args is not MessengerUiMessage message)
            return;

        var pda = GetEntity(args.LoaderUid);
        if (!_viewers.TryGetValue(pda, out var viewer) || viewer.Actor != args.Actor || !CanView(pda, args.Actor))
            return;

        if (message.RecipientId == 0 && message.Text == string.Empty)
        {
            if (_timing.CurTime >= viewer.NextRefresh)
            {
                viewer.NextRefresh = _timing.CurTime + TimeSpan.FromMilliseconds(500);
                Publish(pda, viewer, GetState(pda));
            }
            return;
        }

        var error = Send(pda, message.OwnerId, message.RecipientId, message.Text);
        var state = GetState(pda);
        state.LastRequest = message.Request;
        state.Sent = error == null;
        if (error != null)
            state.Status = Loc.GetString(error);
        Publish(pda, viewer, state);
    }

    private void Publish(EntityUid pda, Viewer viewer, MessengerUiState state)
    {
        viewer.Card = CompOrNull<PdaComponent>(pda)?.ContainedId;
        viewer.Last = state;
        viewer.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(2);
        // SetUiState would replicate the inbox to other clients in view.
        _ui.ServerSendUiMessage(pda, PdaUiKey.Key, new MessengerDeliveryMessage(state), viewer.Actor);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        foreach (var (pda, viewer) in _viewers)
        {
            if (_timing.CurTime >= viewer.NextUpdate || viewer.Card != CompOrNull<PdaComponent>(pda)?.ContainedId)
                UpdateViewer(pda, viewer);
        }
    }

    private void UpdateViewer(EntityUid pda, Viewer viewer, bool force = false)
    {
        if (!CanView(pda, viewer.Actor))
        {
            _viewers.Remove(pda);
            return;
        }

        viewer.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(2);
        var state = GetState(pda);
        if (!force && viewer.Card == CompOrNull<PdaComponent>(pda)?.ContainedId &&
            viewer.Last is { } last && last.OwnerId == state.OwnerId && last.OwnerJob == state.OwnerJob &&
            last.Online == state.Online && last.Contacts.SequenceEqual(state.Contacts))
            return;

        Publish(pda, viewer, state);
    }
}
