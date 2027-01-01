using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.CrewBank;

[Serializable, NetSerializable]
public sealed class CrewBankUiMessage(int ownerId, int recipientId, int amount, int request = 0, int token = 0)
    : CartridgeMessageEvent
{
    public readonly int OwnerId = ownerId;
    public readonly int RecipientId = recipientId;
    public readonly int Amount = amount;
    public readonly int Request = request;
    public readonly int Token = token;
}

[Serializable, NetSerializable]
public sealed record CrewBankContact(int Id, string Name);

[Serializable, NetSerializable]
public sealed record CrewBankEntry(string Kind, int Amount, int Balance, string PeerName);

[Serializable, NetSerializable]
public sealed class CrewBankUiState : BoundUserInterfaceState
{
    public int OwnerId;
    public string OwnerName = string.Empty;
    public int Balance;
    public int Salary;
    public int RemainingSeconds;
    public List<CrewBankContact> Contacts = new();
    public List<CrewBankEntry> History = new();
    public string Status = string.Empty;
    public int LastRequest;
    public bool Sent;
    public int Token;
}

// Balance and statement are sent only to the current viewer.
[Serializable, NetSerializable]
public sealed class CrewBankDeliveryMessage(CrewBankUiState state) : BoundUserInterfaceMessage
{
    public readonly CrewBankUiState State = state;
}
