using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.EnergyCore;

[Serializable, NetSerializable]
public enum WorkstationEnergyConsoleUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum EnergyCoreStatus : byte
{
    NoLink,
    AmbiguousLink,
    NoPipe,
    NoFuel,
    Unanchored,
    NoPower,
    Ready,
    Running,
    NoCable,
}

[Serializable, NetSerializable]
public sealed class WorkstationEnergyConsoleState(
    NetEntity? core,
    EnergyCoreStatus status,
    float fuelMoles,
    float outputWatts,
    float molesPerSecond) : BoundUserInterfaceState
{
    public readonly NetEntity? Core = core;
    public readonly EnergyCoreStatus Status = status;
    public readonly float FuelMoles = fuelMoles;
    public readonly float OutputWatts = outputWatts;
    public readonly float MolesPerSecond = molesPerSecond;
}

/// <summary>Target the observed core so a link change cannot redirect a pending command.</summary>
[Serializable, NetSerializable]
public sealed class WorkstationEnergyConsoleToggle(NetEntity core, bool enabled) : BoundUserInterfaceMessage
{
    public readonly NetEntity Core = core;
    public readonly bool Enabled = enabled;
}
