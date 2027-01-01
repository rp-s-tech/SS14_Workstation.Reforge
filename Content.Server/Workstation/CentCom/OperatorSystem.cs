using System.Linq;
using System.Numerics;
using Content.Server.Administration.Managers;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Events;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared.Access.Systems;
using Content.Shared.Fax.Components;
using Content.Shared.GameTicking;
using Content.Shared.Ghost.Components;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Roles.Jobs;
using Content.Shared.Station.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.CentCom;

[RegisterComponent]
public sealed partial class OperatorSpawnPointComponent : Component;

public sealed partial class OperatorSystem : EntitySystem
{
    private const string JobId = "WorkstationCentComOperator";

    [Dependency] private IBanManager _bans = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private EmergencyShuttleSystem _shuttle = default!;
    [Dependency] private StationSystem _stations = default!;
    [Dependency] private StationSpawningSystem _spawning = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedRoleSystem _roles = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedIdCardSystem _cards = default!;
    [Dependency] private AccessReaderSystem _readers = default!;

    /// <summary>Check the current mind and worn credential again for every privileged action.</summary>
    public bool IsOperator(EntityUid user)
    {
        return _mobs.IsAlive(user) &&
               _minds.TryGetMind(user, out var mindId, out var mind) &&
               mind.OwnedEntity == user && !mind.IsVisitingEntity &&
               _jobs.MindTryGetJob(mindId, out var job) && job.ID == JobId &&
               HasCredential(user);
    }

    private bool HasCredential(EntityUid user)
    {
        return _inventory.TryGetSlotEntity(user, "id", out var id) &&
               _cards.TryGetIdCard(id.Value, out var card) &&
               _readers.FindAccessTags(user, [card.Owner]).Contains(JobId);
    }

    internal IEnumerable<EntityUid> GetStations()
        => _stations.GetStationsSet().Where(station => _shuttle.GetCentcommGrid(station) != null);

    /// <summary>Called only by the admin command. Returns a localized error key on failure.</summary>
    internal string? Assign(ICommonSession player, EntityUid station)
    {
        if (_ticker.RunLevel != GameRunLevel.InRound)
            return "shell-can-only-run-while-round-is-active";

        if (!_ticker.PlayerGameStatuses.TryGetValue(player.UserId, out var status) ||
            status != PlayerGameStatus.JoinedGame ||
            player.AttachedEntity is not { } ghost ||
            !TryComp<GhostComponent>(ghost, out var observer) || observer.CanReturnToBody ||
            MetaData(ghost).EntityPrototype?.ID != ServerGameTicker.ObserverPrototypeName.Id ||
            !_minds.TryGetMind(player, out var oldMind, out var current) ||
            current.OwnedEntity != ghost || current.IsVisitingEntity ||
            !_roles.MindHasRole<ObserverRoleComponent>(oldMind))
            return "cmd-wsccoperator-observer";

        var allowed = new IsRoleAllowedEvent(player, [JobId], null);
        RaiseLocalEvent(ref allowed);
        if (allowed.Cancelled || _bans.GetJobBans(player.UserId) is not { } bans || bans.Contains(JobId))
            return "cmd-wsccoperator-restricted";

        if (_shuttle.GetCentcommGrid(station) is not { } grid ||
            !TryGetSpawnPoint(grid, Comp<StationCentcommComponent>(station).LoadedMapPath,
                out var location, out var console))
            return "cmd-wsccoperator-no-spawn";

        // Use the player's species and survival loadout without registering a station job or extended access.
        var actor = _spawning.SpawnPlayerMob(location, JobId, _ticker.GetPlayerProfile(player), null);
        if (!HasCredential(actor))
        {
            QueueDel(actor);
            return "cmd-wsccoperator-no-id";
        }

        if (console is { } position)
            SpawnAttachedTo("WorkstationCentComConsole", position);

        _minds.WipeMind(player);
        var mind = _minds.CreateMind(player.UserId, Name(actor));
        _minds.SetUserId(mind, player.UserId);
        _minds.TransferTo(mind, actor);
        _roles.MindAddJobRole(mind.Owner, mind.Comp, silent: true, jobPrototype: JobId);
        Log.Info($"Assigned {player.Name} to {ToPrettyString(actor)} as CentCom operator for {ToPrettyString(station)}.");
        return null;
    }

    internal bool TryGetSpawnPoint(EntityUid grid, ResPath? mapPath,
        out EntityCoordinates location, out EntityCoordinates? console)
    {
        console = null;
        location = default;
        var markers = EntityQueryEnumerator<OperatorSpawnPointComponent, TransformComponent>();
        while (markers.MoveNext(out _, out _, out var transform))
        {
            if (transform.GridUid != grid || !IsFree(transform.Coordinates))
                continue;

            location = transform.Coordinates;
            return true;
        }

        // The upstream layout has a chair north of the fax and a wired tile behind it.
        // Only provision this desk on explicit assignment, never during evacuation or map load.
        if (mapPath != StationCentcommComponent.DefaultMap)
            return false;

        var faxes = EntityQueryEnumerator<FaxMachineComponent, TransformComponent>();
        while (faxes.MoveNext(out var fax, out _, out var transform))
        {
            if (transform.ParentUid != grid || !transform.Anchored ||
                MetaData(fax).EntityPrototype?.ID != "FaxMachineCentcom")
                continue;

            location = new EntityCoordinates(grid, transform.LocalPosition + Vector2.UnitY);
            if (!IsFree(location))
                continue;

            var consoles = EntityQueryEnumerator<WorkstationCentComConsoleComponent, TransformComponent>();
            while (consoles.MoveNext(out _, out var terminal, out var terminalTransform))
            {
                if (terminal.Operator && terminalTransform.GridUid == grid)
                    return true;
            }

            console = new EntityCoordinates(grid, transform.LocalPosition + 2 * Vector2.UnitY);
            return IsFree(console.Value);
        }

        return false;
    }

    private bool IsFree(EntityCoordinates coordinates)
        => _turf.TryGetTileRef(coordinates, out var tile) &&
           !_turf.IsSpace(tile.Value) && !_turf.IsTileBlocked(tile.Value, CollisionGroup.MobMask);
}
