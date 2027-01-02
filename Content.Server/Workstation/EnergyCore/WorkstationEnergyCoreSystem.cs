using Content.Server.Power.Components;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.ActionBlocker;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Components;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.Interaction;
using Content.Shared.Power;
using Content.Shared.Workstation.EnergyCore;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server.Workstation.EnergyCore;

/// <summary>
/// Experimental, manually linked generators. Device links are the authority, never the last console
/// to send a message. The controller stored on a running core identifies who started this run.
/// </summary>
public sealed partial class WorkstationEnergyCoreSystem : EntitySystem
{
    [Dependency] private DeviceLinkSystem _links = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private AccessReaderSystem _reader = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;

    private const WorkstationEnergyConsoleUiKey Key = WorkstationEnergyConsoleUiKey.Key;
    private static readonly DeviceLink Link = new("WorkstationEnergyCoreOutput", "WorkstationEnergyCoreInput");
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _nextRefresh;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WorkstationEnergyConsoleComponent, BoundUIOpenedEvent>(OnOpened);
        SubscribeLocalEvent<WorkstationEnergyConsoleComponent, WorkstationEnergyConsoleToggle>(OnToggle);
        SubscribeLocalEvent<WorkstationEnergyConsoleComponent, PowerChangedEvent>(OnPower);
        SubscribeLocalEvent<WorkstationEnergyConsoleComponent, AnchorStateChangedEvent>(OnConsoleAnchor);
        SubscribeLocalEvent<WorkstationEnergyConsoleComponent, NewLinkEvent>(OnLinked);
        SubscribeLocalEvent<WorkstationEnergyCoreComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<WorkstationEnergyCoreComponent, EntityUnpausedEvent>(OnUnpaused);
        SubscribeLocalEvent<WorkstationEnergyCoreComponent, AnchorStateChangedEvent>(OnCoreAnchor);
        SubscribeLocalEvent<WorkstationEnergyCoreComponent, SinkPortDisconnectedEvent>(OnDisconnected);
        SubscribeLocalEvent<WorkstationEnergyCoreComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<WorkstationEnergyCoreComponent> ent, ref ComponentStartup args)
    {
        // A saved supplier may have been enabled. A restored installation must be started by hand.
        SetOutput(ent.Owner, 0f);
        _appearance.SetData(ent.Owner, PowerDeviceVisuals.Powered, false);
    }

    private void OnUnpaused(Entity<WorkstationEnergyCoreComponent> ent, ref EntityUnpausedEvent args)
    {
        if (ent.Comp.Generating)
            ent.Comp.NextConsumption += args.PausedTime;
    }

    private void OnOpened(Entity<WorkstationEnergyConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (Equals(args.UiKey, Key))
            _ui.SetUiState(ent.Owner, Key, GetState(ent.Owner));
    }

    private void OnToggle(Entity<WorkstationEnergyConsoleComponent> ent, ref WorkstationEnergyConsoleToggle args)
    {
        if (!Equals(args.UiKey, Key) || !_ui.IsUiOpen(ent.Owner, Key, args.Actor))
            return;

        if (!_blocker.CanInteract(args.Actor, ent.Owner) ||
            !_interaction.InRangeUnobstructed(args.Actor, ent.Owner, range: 2f) ||
            !TryComp(ent.Owner, out AccessReaderComponent? reader) || !_reader.IsAllowed(args.Actor, ent.Owner, reader))
        {
            _ui.CloseUi(ent.Owner, Key, args.Actor);
            return;
        }

        if (TryGetEntity(args.Core, out var target))
            TrySetRunning(ent.Owner, target.Value, args.Enabled);

        _ui.SetUiState(ent.Owner, Key, GetState(ent.Owner));
    }

    private void OnPower(Entity<WorkstationEnergyConsoleComponent> ent, ref PowerChangedEvent args)
    {
        if (!args.Powered)
            StopControlled(ent.Owner);
    }

    private void OnConsoleAnchor(Entity<WorkstationEnergyConsoleComponent> ent, ref AnchorStateChangedEvent args)
    {
        if (!args.Anchored)
            StopControlled(ent.Owner);
    }

    private void OnCoreAnchor(Entity<WorkstationEnergyCoreComponent> ent, ref AnchorStateChangedEvent args)
    {
        if (!args.Anchored)
            Stop(ent.Owner, ent.Comp);
    }

    private void OnShutdown(Entity<WorkstationEnergyCoreComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent.Owner))
            Stop(ent.Owner, ent.Comp);
    }

    private void OnDisconnected(Entity<WorkstationEnergyCoreComponent> ent, ref SinkPortDisconnectedEvent args)
    {
        if (args.Port == Link.Sink && !TerminatingOrDeleted(ent.Owner))
            Stop(ent.Owner, ent.Comp);
    }

    private void OnLinked(Entity<WorkstationEnergyConsoleComponent> ent, ref NewLinkEvent args)
    {
        if (args.SourcePort != Link.Source || args.SinkPort != Link.Sink)
            return;

        // A second controller or target must not take over a running generator.
        StopControlled(ent.Owner);
        if (TryComp(args.Sink, out WorkstationEnergyCoreComponent? core))
            Stop(args.Sink, core);
    }

    private void StopControlled(EntityUid console)
    {
        if (!TryComp(console, out DeviceLinkSourceComponent? source))
            return;

        foreach (var target in source.LinkedPorts.Keys)
        {
            if (TryComp(target, out WorkstationEnergyCoreComponent? core) && core.Controller == console)
                Stop(target, core);
        }
    }

    private void Stop(EntityUid uid, WorkstationEnergyCoreComponent core)
    {
        if (!core.Generating)
            return;

        core.Generating = false;
        core.Controller = null;
        core.NextConsumption = default;
        SetOutput(uid, 0f);
        _appearance.SetData(uid, PowerDeviceVisuals.Powered, false);
    }

    private EnergyCoreStatus ResolveLink(EntityUid console, out EntityUid target)
    {
        target = EntityUid.Invalid;
        if (TerminatingOrDeleted(console) || !HasComp<WorkstationEnergyConsoleComponent>(console) ||
            !TryComp(console, out ApcPowerReceiverComponent? receiver) || !receiver.Powered)
            return EnergyCoreStatus.NoPower;

        var transform = Transform(console);
        if (!transform.Anchored || transform.GridUid is not { } grid)
            return EnergyCoreStatus.Unanchored;

        if (!TryComp(console, out DeviceLinkSourceComponent? source))
            return EnergyCoreStatus.NoLink;

        foreach (var (uid, ports) in source.LinkedPorts)
        {
            if (!ports.Contains(Link) || TerminatingOrDeleted(uid) || !HasComp<WorkstationEnergyCoreComponent>(uid))
                continue;

            if (target.IsValid())
                return EnergyCoreStatus.AmbiguousLink;

            target = uid;
        }

        if (!target.IsValid() || !TryComp(target, out DeviceLinkSinkComponent? sink) ||
            Transform(target).GridUid != grid)
            return EnergyCoreStatus.NoLink;

        if (!Transform(target).Anchored)
            return EnergyCoreStatus.Unanchored;

        var paired = false;
        foreach (var other in sink.LinkedSources)
        {
            if (other == console)
                paired = true;
            else if (HasComp<WorkstationEnergyConsoleComponent>(other) &&
                _links.GetLinks(other, target).Contains(Link))
                return EnergyCoreStatus.AmbiguousLink;
        }

        return paired ? EnergyCoreStatus.Ready : EnergyCoreStatus.NoLink;
    }

    public WorkstationEnergyConsoleState GetState(EntityUid console)
    {
        var status = ResolveLink(console, out var uid);
        if (status != EnergyCoreStatus.Ready)
            return new(null, status, 0f, 0f, 0f);

        var core = Comp<WorkstationEnergyCoreComponent>(uid);
        status = CheckNetwork(uid, core, out var moles);
        if (core.Generating && core.Controller == console && status is EnergyCoreStatus.Ready or EnergyCoreStatus.NoFuel)
            status = EnergyCoreStatus.Running;

        return new(GetNetEntity(uid), status, moles,
            status == EnergyCoreStatus.Running ? core.OutputWatts : 0f, core.MolesPerSecond);
    }

    public bool TrySetRunning(EntityUid console, EntityUid target, bool running)
    {
        if (ResolveLink(console, out var uid) != EnergyCoreStatus.Ready || uid != target)
            return false;

        var core = Comp<WorkstationEnergyCoreComponent>(uid);
        if (core.Generating && core.Controller != console)
            return false;

        if (!running)
        {
            Stop(uid, core);
            return true;
        }

        if (core.Generating)
            return true;

        // Pay for the first second up front so toggling cannot produce free electricity.
        if (!float.IsFinite(core.OutputWatts) || core.OutputWatts <= 0 ||
            !float.IsFinite(core.MolesPerSecond) || core.MolesPerSecond <= 0 ||
            CheckNetwork(uid, core, out _) != EnergyCoreStatus.Ready ||
            !ConsumeFuel(uid, core.MolesPerSecond))
            return false;

        core.Controller = console;
        core.Generating = true;
        core.NextConsumption = _timing.CurTime + Interval;
        SetOutput(uid, core.OutputWatts);
        _appearance.SetData(uid, PowerDeviceVisuals.Powered, true);
        return true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var cores = EntityQueryEnumerator<WorkstationEnergyCoreComponent>();
        while (cores.MoveNext(out var uid, out var core))
        {
            if (!core.Generating || core.NextConsumption > now)
                continue;

            if (core.Controller is not { } console ||
                ResolveLink(console, out var target) != EnergyCoreStatus.Ready || target != uid ||
                CheckNetwork(uid, core, out _) != EnergyCoreStatus.Ready ||
                !ConsumeFuel(uid, core.MolesPerSecond))
            {
                Stop(uid, core);
                continue;
            }

            core.NextConsumption += Interval;
        }

        if (_nextRefresh > now)
            return;

        _nextRefresh = now + Interval;
        var consoles = EntityQueryEnumerator<WorkstationEnergyConsoleComponent>();
        while (consoles.MoveNext(out var uid, out _))
        {
            if (_ui.IsUiOpen(uid, Key))
                _ui.SetUiState(uid, Key, GetState(uid));
        }
    }
}
