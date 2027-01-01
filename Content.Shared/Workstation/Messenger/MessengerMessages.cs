using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Messenger;

[Serializable, NetSerializable]
public sealed class MessengerUiMessage(int ownerId, int recipientId, string text, int request = 0) : CartridgeMessageEvent
{
    public const int MaxLength = 300;

    public readonly int OwnerId = ownerId;
    public readonly int RecipientId = recipientId;
    public readonly string Text = text;
    public readonly int Request = request;
}

[Serializable, NetSerializable]
public sealed record MessengerContact(int Id, string Name, string Job);

[Serializable, NetSerializable]
public sealed record MessengerEntry(int PeerId, string PeerName, bool Outgoing, string Text, string Time);

[Serializable, NetSerializable]
public sealed class MessengerUiState : BoundUserInterfaceState
{
    public int OwnerId;
    public string OwnerName = string.Empty;
    public string OwnerJob = string.Empty;
    public bool Online;
    public List<MessengerContact> Contacts = new();
    public List<MessengerEntry> History = new();
    public string Status = string.Empty;
    public int LastRequest;
    public bool Sent;
}

// Never put private mail in the replicated state of the PDA.
[Serializable, NetSerializable]
public sealed class MessengerDeliveryMessage(MessengerUiState state) : BoundUserInterfaceMessage
{
    public readonly MessengerUiState State = state;
}
