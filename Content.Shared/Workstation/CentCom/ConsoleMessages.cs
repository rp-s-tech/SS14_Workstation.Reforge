using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.CentCom;

[Serializable, NetSerializable]
public enum WorkstationCentComUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum CentComAction : byte
{
    Select,
    Refresh,
    Report,
    Reply,
    Announce,
    News,
    Form,
    Reprint,
    RequestResponse,
}

public static class CentComLimits
{
    public const int Report = 512;
    public const int Announcement = 256;
    public const int News = 1000;
}

[Serializable, NetSerializable]
public sealed class WorkstationCentComMessage(
    CentComAction action,
    NetEntity station,
    string text = "",
    int reportId = 0,
    int orderId = 0) : BoundUserInterfaceMessage
{
    public readonly CentComAction Action = action;
    public readonly NetEntity Station = station;
    public readonly string Text = text;
    public readonly int ReportId = reportId;
    public readonly int OrderId = orderId;
}

[Serializable, NetSerializable]
public sealed class CentComStationInfo(NetEntity id, string name)
{
    public readonly NetEntity Id = id;
    public readonly string Name = name;
}

/// <summary>
/// A private response to the requesting user. Never replicate the console's
/// last selected station or its documents as a shared UI state.
/// </summary>
[Serializable, NetSerializable]
public sealed class WorkstationCentComState : BoundUserInterfaceMessage
{
    public bool IsOperator;
    public List<CentComStationInfo> Stations = new();
    public NetEntity? Selected;
    public int CrewCount;
    public int OrderId;
    public string Goal = string.Empty;
    public List<string> History = new();
    public List<int> InboxIndices = new();
    public List<int> ReportIds = new();
    public List<int> DocumentIds = new();
    public string Status = string.Empty;
    public CentComAction? Succeeded;
}
