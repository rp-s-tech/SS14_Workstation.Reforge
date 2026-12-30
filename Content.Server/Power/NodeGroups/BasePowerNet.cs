using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Power.Pow3r;
using Content.Shared.NodeContainer;
using Robust.Shared.Utility;

namespace Content.Server.Power.NodeGroups;

public abstract class BasePowerNet<TNetType> : BaseNetConnectorNodeGroup<TNetType>, IBasePowerNet
    where TNetType : IBasePowerNet
{
    [ViewVariables] public readonly List<PowerConsumerComponent> Consumers = new();
    [ViewVariables] public readonly List<PowerSupplierComponent> Suppliers = new();
    public PowerNetSystem PowerNetSystem = default!;

    [ViewVariables]
    public PowerState.Network NetworkNode { get; } = new();

    public override void Initialize(Node sourceNode, IEntityManager entMan)
    {
        base.Initialize(sourceNode, entMan);
        PowerNetSystem = entMan.EntitySysManager.GetEntitySystem<PowerNetSystem>();
    }

    public bool IsConnectedNetwork => NodeCount > 1;

    public void AddConsumer(PowerConsumerComponent consumer)
    {
        DebugTools.Assert(consumer.NetworkLoad.LinkedNetwork == default);
        consumer.NetworkLoad.LinkedNetwork = default;
        Consumers.Add(consumer);
        QueueNetworkReconnect();
    }

    public void RemoveConsumer(PowerConsumerComponent consumer)
    {
        // Linked network can be default if it was re-connected twice in one tick.
        DebugTools.Assert(consumer.NetworkLoad.LinkedNetwork == default || consumer.NetworkLoad.LinkedNetwork == NetworkNode.Id);
        consumer.NetworkLoad.LinkedNetwork = default;
        Consumers.Remove(consumer);
        QueueNetworkReconnect();
    }

    public void AddSupplier(PowerSupplierComponent supplier)
    {
        DebugTools.Assert(supplier.NetworkSupply.LinkedNetwork == default);
        supplier.NetworkSupply.LinkedNetwork = default;
        Suppliers.Add(supplier);
        QueueNetworkReconnect();
    }

    public void RemoveSupplier(PowerSupplierComponent supplier)
    {
        // Linked network can be default if it was re-connected twice in one tick.
        DebugTools.Assert(supplier.NetworkSupply.LinkedNetwork == default || supplier.NetworkSupply.LinkedNetwork == NetworkNode.Id);
        supplier.NetworkSupply.LinkedNetwork = default;
        Suppliers.Remove(supplier);
        QueueNetworkReconnect();
    }

    public override string? GetDebugData()
    {
        if (PowerNetSystem == null)
            return null;

        var ps = PowerNetSystem.GetNetworkStatistics(NetworkNode);
        var storageRatio = ps.InStorageCurrent / Math.Max(ps.InStorageMax, 1.0f);
        var outStorageRatio = ps.OutStorageCurrent / Math.Max(ps.OutStorageMax, 1.0f);
        return Loc.GetString("ws-power-statistics",
            ("supply", ps.SupplyCurrent.ToString("G3")),
            ("batteries", ps.SupplyBatteries.ToString("G3")),
            ("theoretical", ps.SupplyTheoretical.ToString("G3")),
            ("consumption", ps.Consumption.ToString("G3")),
            ("input", ps.InStorageCurrent.ToString("G3")),
            ("inputMax", ps.InStorageMax.ToString("G3")),
            ("inputRatio", storageRatio.ToString("P1")),
            ("output", ps.OutStorageCurrent.ToString("G3")),
            ("outputMax", ps.OutStorageMax.ToString("G3")),
            ("outputRatio", outStorageRatio.ToString("P1")));
    }

    public abstract void QueueNetworkReconnect();
}
