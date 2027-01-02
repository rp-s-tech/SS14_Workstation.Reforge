using Robust.Shared.Serialization;

namespace Content.Shared.Security.Components;

[Serializable, NetSerializable]
public enum GenpopAction : byte
{
    Refresh,
    Extend,
    Release,
    Print,
}

[Serializable, NetSerializable]
public sealed class GenpopManageMessage(NetEntity card, GenpopAction action, int minutes = 0)
    : BoundUserInterfaceMessage
{
    public const int MaxMinutes = 60;
    public const int MaxTotalMinutes = 1440;

    public readonly NetEntity Card = card;
    public readonly GenpopAction Action = action;
    public readonly int Minutes = minutes;
}

/// <summary>
/// Sent directly to the officer. A replicated locker state would disclose the
/// prisoner's details to other viewers in range.
/// </summary>
[Serializable, NetSerializable]
public sealed class GenpopManageState(NetEntity card, string name, string crime,
    TimeSpan duration, TimeSpan? remaining, bool expired = false) : BoundUserInterfaceMessage
{
    public readonly NetEntity Card = card;
    public readonly string Name = name;
    public readonly string Crime = crime;
    public readonly TimeSpan Duration = duration;
    public readonly TimeSpan? Remaining = remaining;
    public readonly bool Expired = expired;
}
