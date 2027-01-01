using Content.Server.GameTicking;
using Content.Server.Preferences.Managers;
using Content.Server.Workstation.Economy;
using Content.Shared.Access.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles.Jobs;
using Content.Shared.StationRecords;
using Content.Shared.StationRecords.Components;
using Content.Shared.StationRecords.Systems;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Network;

namespace Content.Server.Workstation.Bank;

/// <summary>One account per character slot for the round. Only the current spawn can earn or spend.</summary>
public sealed partial class CrewBankSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private SharedIdCardSystem _cards = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private StationRecordsSystem _records = default!;

    private sealed class Employment
    {
        public EntityUid Mind;
        public EntityUid Station;
        public EntityUid? Card;
        public StationRecordKey? Record;
        public string Name = string.Empty;
        public string Job = string.Empty;
        public string MindJob = string.Empty;
        public string RecordJob = string.Empty;
        public double WorkedSeconds;
        public long PayPeriod;
    }

    private readonly Dictionary<CrewAccountId, Employment> _employees = new();
    private readonly Dictionary<NetUserId, CrewAccountId> _active = new();
    private readonly Dictionary<EntityUid, CrewAccountId> _cardAccounts = new();
    private double _elapsed;

    public CrewLedger Ledger { get; } = new();
    public bool Enabled => _config.GetCVar(CrewBankCVars.Enabled);
    public IEnumerable<CrewAccountId> Accounts => Enabled ? _employees.Keys : Array.Empty<CrewAccountId>();
    private int Interval => Math.Max(1, _config.GetCVar(CrewBankCVars.SalaryInterval));

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawn, after: [typeof(StationRecordsSystem)]);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _employees.Clear();
            _active.Clear();
            _cardAccounts.Clear();
            _elapsed = 0;
            Ledger.Clear();
        });
    }

    private void OnSpawn(PlayerSpawnCompleteEvent args)
    {
        var owner = args.Player.UserId;
        if (_active.Remove(owner, out var previous) && _employees[previous].Card is { } oldCard)
            _cardAccounts.Remove(oldCard);

        if (!Enabled || args.JobId is not { } job ||
            !_preferences.TryGetCachedPreferences(owner, out var prefs) ||
            !_minds.TryGetMind(owner, out var mindId, out var mind) || mind.OwnedEntity != args.Mob)
            return;

        var id = new CrewAccountId(owner, prefs.SelectedCharacterIndex);
        if (!_employees.TryGetValue(id, out var employee))
        {
            if (!Ledger.TryOpen(id, Math.Max(0, _config.GetCVar(CrewBankCVars.InitialBalance))))
                return;

            employee = new Employment();
            _employees.Add(id, employee);
        }

        _active[owner] = id;
        employee.Mind = mindId.Value;
        employee.Name = args.Profile.Name;
        employee.Station = args.Station;
        employee.Card = null;
        employee.Record = null;
        employee.MindJob = employee.RecordJob = job;
        SetJob(employee, job);

        // Bind only the issued credential. A held card or a later change of name never grants access.
        if (!_inventory.TryGetSlotEntity(args.Mob, "id", out var slot) ||
            !_cards.TryGetIdCard(slot.Value, out var card))
            return;

        employee.Card = card.Owner;
        _cardAccounts[card.Owner] = id;
        if (TryComp<StationRecordKeyStorageComponent>(card.Owner, out var storage) &&
            storage.Key is { } key && key.OriginStation == args.Station &&
            _records.TryGetRecord<GeneralStationRecord>(key, out var record))
        {
            // Respawns can reuse a station record by name. Its old job must not override this spawn.
            employee.Record = key;
            employee.RecordJob = record.JobPrototype;
        }
    }

    public bool TryGetAccount(EntityUid user, out CrewAccountId account)
    {
        account = default;
        return Enabled &&
               _players.TryGetSessionByEntity(user, out var session) &&
               _active.TryGetValue(session.UserId, out account) &&
               OwnsBody(account, _employees[account], user);
    }

    private bool OwnsBody(CrewAccountId id, Employment employee, EntityUid user)
    {
        return _minds.TryGetMind(id.Owner, out var mindId, out var mind) &&
               mindId == employee.Mind && mind.OwnedEntity == user && !mind.IsVisitingEntity;
    }

    public bool TryGetAccountForCard(EntityUid card, out CrewAccountId account)
    {
        account = default;
        return Enabled && !TerminatingOrDeleted(card) && _cardAccounts.TryGetValue(card, out account);
    }

    public bool TryGetDetails(CrewAccountId id, out string name, out string jobId, out EntityUid station)
    {
        name = jobId = string.Empty;
        station = default;
        if (!Enabled || !_employees.TryGetValue(id, out var employee))
            return false;

        name = employee.Name;
        jobId = employee.Job;
        station = employee.Station;
        return true;
    }

    public bool TryGetSalary(CrewAccountId account, out int salary, out TimeSpan remaining)
    {
        salary = 0;
        remaining = TimeSpan.Zero;
        if (!Enabled || !_employees.TryGetValue(account, out var employee))
            return false;

        salary = ProtoMan.Index(WorkstationSalariesPrototype.Standard).GetRate(employee.Job);
        if (salary > 0)
            remaining = TimeSpan.FromSeconds(Math.Max(0, Interval - employee.WorkedSeconds));
        return true;
    }

    private static void SetJob(Employment employee, string job)
    {
        if (job == employee.Job)
            return;

        employee.Job = job;
        employee.WorkedSeconds = 0;
    }

    private void RefreshJob(Employment employee)
    {
        // The ID console synchronizes the station record without rewriting the mind role.
        // Observe changes to both sources, never the editable text on a card.
        if (employee.Record is { } key &&
            _records.TryGetRecord<GeneralStationRecord>(key, out var record) &&
            employee.RecordJob != record.JobPrototype)
            SetJob(employee, employee.RecordJob = record.JobPrototype);

        var mindJob = _jobs.MindTryGetJob(employee.Mind, out var prototype) ? prototype.ID : string.Empty;
        if (employee.MindJob != mindJob)
            SetJob(employee, employee.MindJob = mindJob);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!Enabled || _ticker.RunLevel != GameRunLevel.InRound || _active.Count == 0)
            return;

        // Sample service twice per simulation second, without catching up time spent disconnected.
        _elapsed += frameTime;
        if (_elapsed < 0.5)
            return;

        var elapsed = _elapsed;
        _elapsed = 0;
        var interval = Interval;
        var rates = ProtoMan.Index(WorkstationSalariesPrototype.Standard);
        foreach (var id in _active.Values)
        {
            var employee = _employees[id];
            if (!_players.TryGetSessionById(id.Owner, out var session) ||
                session.AttachedEntity is not { } user ||
                !OwnsBody(id, employee, user) || !_mobs.IsAlive(user) ||
                TerminatingOrDeleted(employee.Station))
                continue;

            RefreshJob(employee);
            var rate = rates.GetRate(employee.Job);
            if (rate == 0)
                continue;

            employee.WorkedSeconds += elapsed;
            if (employee.WorkedSeconds < interval)
                continue;

            // Changing the interval must not release a backlog of payments at the new rate.
            employee.WorkedSeconds %= interval;
            Ledger.TrySalary(id, rate, $"period-{++employee.PayPeriod}");
        }
    }
}
