using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Server.Power.Nodes;
using Content.Shared.Atmos;
using Content.Shared.NodeContainer;
using Content.Shared.Workstation.EnergyCore;

namespace Content.Server.Workstation.EnergyCore;

public sealed partial class WorkstationEnergyCoreSystem
{
    [Dependency] private NodeContainerSystem _coreNodes = default!;

    private EnergyCoreStatus CheckNetwork(EntityUid uid, WorkstationEnergyCoreComponent core, out float fuelMoles)
    {
        var mixture = FuelMixture(uid);
        fuelMoles = mixture?.GetMoles(Gas.Frezon) ?? 0f;

        if (!TryComp<PowerSupplierComponent>(uid, out var supplier) ||
            supplier.Net is not { IsConnectedNetwork: true } ||
            !_coreNodes.TryGetNode(uid, "output", out CableDeviceNode? output) ||
            output.NodeGroup != supplier.Net ||
            !HasConnection(output))
            return EnergyCoreStatus.NoCable;

        if (mixture == null)
            return EnergyCoreStatus.NoPipe;

        return float.IsFinite(core.MolesPerSecond) && core.MolesPerSecond > 0 && fuelMoles >= core.MolesPerSecond
            ? EnergyCoreStatus.Ready
            : EnergyCoreStatus.NoFuel;
    }

    // An isolated port still forms a network of its own and may retain gas after disconnection.
    private bool HasConnection(Node node)
    {
        if (node.NodeGroup == null || !node.Connectable(EntityManager))
            return false;

        foreach (var other in node.ReachableNodes)
        {
            if (other.Owner != node.Owner && other.NodeGroup == node.NodeGroup && other.Connectable(EntityManager))
                return true;
        }

        return false;
    }

    private GasMixture? FuelMixture(EntityUid uid)
    {
        if (!_coreNodes.TryGetNode(uid, "pipe", out PipeNode? pipe) || !HasConnection(pipe) || pipe.Air.Immutable)
            return null;

        return pipe.Air;
    }

    private bool ConsumeFuel(EntityUid uid, float moles)
    {
        if (!float.IsFinite(moles) || moles <= 0 ||
            FuelMixture(uid) is not { } mixture || mixture.GetMoles(Gas.Frezon) < moles)
            return false;

        mixture.AdjustMoles(Gas.Frezon, -moles);
        return true;
    }

    private void SetOutput(EntityUid uid, float watts)
    {
        if (!TryComp<PowerSupplierComponent>(uid, out var supplier))
            return;

        if (!float.IsFinite(watts) || watts < 0)
            watts = 0;

        var enabled = watts > 0;
        if (supplier.Enabled == enabled && supplier.MaxSupply == watts)
            return;

        supplier.MaxSupply = watts;
        supplier.SupplyRampTolerance = watts;
        supplier.Enabled = enabled;
    }
}
