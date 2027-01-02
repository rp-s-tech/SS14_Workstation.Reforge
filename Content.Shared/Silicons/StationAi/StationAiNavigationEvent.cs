using System.Numerics;
using Robust.Shared.Serialization;

namespace Content.Shared.Silicons.StationAi;

/// <summary>
/// A point on a nav map in grid-local coordinates. Only the server chooses the eye to move.
/// </summary>
[Serializable, NetSerializable]
public sealed class StationAiNavigationEvent(NetEntity grid, Vector2 position) : EntityEventArgs
{
    public readonly NetEntity Grid = grid;
    public readonly Vector2 Position = position;
}

[Serializable, NetSerializable]
public sealed class StationAiNavigationDeniedEvent : EntityEventArgs
{
}
