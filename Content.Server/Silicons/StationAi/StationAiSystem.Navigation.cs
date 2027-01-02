using System.Numerics;
using Content.Server.Power.Components;
using Content.Shared.DeviceNetwork;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.DeviceNetwork.Systems;
using Content.Shared.Silicons.StationAi;
using Content.Shared.SurveillanceCamera.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Player;

namespace Content.Server.Silicons.StationAi;

public sealed partial class StationAiSystem
{
    [Dependency] private DeviceNetworkSystem _navigationNetwork = default!;

    private void OnNavigationRequest(StationAiNavigationEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } actor ||
            !TryComp<ActorComponent>(actor, out var controller) || controller.PlayerSession != args.SenderSession ||
            !TryGetCore(actor, out var core) || core.Comp == null ||
            core.Comp.NextNavigationRequest > _timing.CurTime)
            return;

        core.Comp.NextNavigationRequest = _timing.CurTime + TimeSpan.FromMilliseconds(350);
        if (!TryGetEntity(msg.Grid, out var grid) || !TryNavigate(actor, grid.Value, msg.Position))
            RaiseNetworkEvent(new StationAiNavigationDeniedEvent(), args.SenderSession);
    }

    internal bool TryNavigate(EntityUid actor, EntityUid grid, Vector2 position)
    {
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) ||
            !TryGetNavigationEye(actor, out var eye, out var core) ||
            !TryComp<ApcPowerReceiverComponent>(core, out var corePower) || !corePower.Powered ||
            !_navigationNetwork.IsDeviceConnected(actor) ||
            Transform(core).GridUid != grid || Transform(eye).MapID != Transform(core).MapID ||
            !TryComp<MapGridComponent>(grid, out var mapGrid) || !mapGrid.LocalAABB.Contains(position) ||
            !TryComp<BroadphaseComponent>(grid, out var broadphase) ||
            _station.GetOwningStation(grid) is not { } station ||
            _station.GetOwningStation(core) != station || _station.GetOwningStation(actor) != station)
            return false;

        var target = new EntityCoordinates(grid, position);
        var tile = Maps.LocalToTile(grid, mapGrid, target);
        if (!Maps.TryGetTileRef(grid, mapGrid, tile, out var tileRef) || tileRef.Tile.IsEmpty)
            return false;

        // The core and holopads can grant normal vision, but cannot relay a camera jump.
        // Filter sources before raycasting so a nearby blind camera cannot borrow their view.
        bool IsOnlineCamera(EntityUid source) =>
            TryComp<SurveillanceCameraComponent>(source, out var camera) && camera.Active && camera.NetworkSet &&
            Transform(source).Anchored && Transform(source).GridUid == grid &&
            _station.GetOwningStation(source) == station &&
            TryComp<ApcPowerReceiverComponent>(source, out var power) && power.Powered &&
            HasComp<WiredNetworkComponent>(source) &&
            TryComp<DeviceNetworkComponent>(source, out var device) && device.NetIdEnum == DeviceNetIdDefaults.Wired &&
            HasCameraChannel(camera, device) &&
            _navigationNetwork.IsDeviceConnected((source, device));

        lock (_vision)
        {
            if (!_vision.IsAccessible((grid, broadphase, mapGrid), tile, includeSource: IsOnlineCamera))
                return false;
        }

        _xforms.SetCoordinates(eye, target);
        return true;
    }

    // A disconnected or retuned camera can still be an AI vision source. Navigation needs
    // its actual surveillance channels, including the network selected on a constructed camera.
    private bool HasCameraChannel(SurveillanceCameraComponent camera, DeviceNetworkComponent device)
    {
        if (device.TransmitFrequency is not { } output ||
            device.ReceiveFrequency is not { } input ||
            !ProtoMan.TryIndex(device.TransmitFrequencyId, out var tx) ||
            tx.Frequency != output.FrequencyId)
            return false;

        if (ProtoMan.TryIndex(device.ReceiveFrequencyId, out var rx) && rx.Frequency == input.FrequencyId)
            return true;

        foreach (var channel in camera.AvailableNetworks)
        {
            if (ProtoMan.TryIndex(channel, out var configured) && configured.Frequency == input.FrequencyId)
                return true;
        }

        return false;
    }
}
