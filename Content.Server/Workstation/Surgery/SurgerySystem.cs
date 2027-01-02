using Content.Server.Workstation.Jobs;
using Content.Server.Workstation.Medical;
using Content.Shared.ActionBlocker;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle.Components;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Workstation.Surgery;
using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Surgery;

[CVarDefs]
public static class SurgeryCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.surgery_enabled", false, CVar.SERVERONLY);
}

public sealed partial class SurgerySystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private MedicalSpecialistAccessSystem _access = default!;
    [Dependency] private OrganAssessmentSystem _organs = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private BloodstreamSystem _blood = default!;

    private enum Stage : byte { Closed, Incised, Retracted }

    private readonly record struct Operation(Stage Stage, uint Revision);
    private readonly Dictionary<EntityUid, Operation> _operations = new();
    private uint _revision;

    public override void Initialize()
    {
        base.Initialize();
        InitializeVerbs();
        SubscribeLocalEvent<BloodstreamComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<BloodstreamComponent, UnbuckledEvent>(OnUnbuckled);
        SubscribeLocalEvent<BloodstreamComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _operations.Clear());
        SubscribeLocalEvent<StrapComponent, MapInitEvent>(OnTableMapInit);
        Subs.CVar(_config, SurgeryCVars.Enabled, OnSettingsChanged);
        Subs.CVar(_config, WorkstationJobCVars.MedicalSpecialistsEnabled, OnSettingsChanged);
    }

    private void OnMobStateChanged(Entity<BloodstreamComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
            _operations.Remove(ent.Owner);
    }

    private void OnUnbuckled(Entity<BloodstreamComponent> ent, ref UnbuckledEvent args)
        => _operations.Remove(ent.Owner);

    private void OnShutdown(Entity<BloodstreamComponent> ent, ref ComponentShutdown args)
        => _operations.Remove(ent.Owner);

    public bool CanOperate(EntityUid user, EntityUid patient, EntityUid tool, out SurgeryStep step, out uint revision)
    {
        step = default;
        revision = default;
        if (!_config.GetCVar(SurgeryCVars.Enabled) || user == patient ||
            TerminatingOrDeleted(user) || TerminatingOrDeleted(patient) || TerminatingOrDeleted(tool) ||
            !TryComp(patient, out BloodstreamComponent? blood) ||
            !TryComp(patient, out BuckleComponent? buckle) || buckle.BuckledTo is not { } table ||
            TerminatingOrDeleted(table) || MetaData(table).EntityPrototype?.ID != "OperatingTable" ||
            !Transform(table).Anchored || !_hands.TryGetActiveItem(user, out var held) || held != tool ||
            !_mobs.IsAlive(user) || !(_mobs.IsAlive(patient) || _mobs.IsCritical(patient)) ||
            !_blocker.CanInteract(user, patient) || !_blocker.CanComplexInteract(user) ||
            !_blocker.CanUseHeldEntity(user, tool) || !_interaction.InRangeUnobstructed(user, patient, range: 1.5f) ||
            !_access.CanOperate(user))
            return false;

        _operations.TryGetValue(patient, out var operation);
        var bleeding = blood.BleedAmount > 0;
        switch (MetaData(tool).EntityPrototype?.ID)
        {
            // ScalpelShiv also inherits Scalpel, but is not a surgical instrument.
            case "Scalpel" or "ScalpelAdvanced" or "ScalpelLaser"
                when operation.Stage == Stage.Closed && (bleeding || CanExtract(patient)):
                step = SurgeryStep.Incise;
                break;
            case "Retractor" when operation.Stage == Stage.Incised:
                step = SurgeryStep.Retract;
                break;
            case "Hemostat" when operation.Stage == Stage.Retracted && (bleeding || CanExtract(patient)):
                step = bleeding ? SurgeryStep.StopBleeding : SurgeryStep.Extract;
                break;
            case "Cautery" when operation.Stage != Stage.Closed:
                step = SurgeryStep.Close;
                break;
            default:
                return false;
        }

        // A surgeon can still close an existing incision if the anatomy changed mid-procedure.
        if (step != SurgeryStep.Close && !_organs.Assess(patient).CanOperate)
            return false;

        // Give even the pre-incision DoAfter a token. Re-buckling or resetting invalidates it.
        if (operation.Revision == 0)
            _operations[patient] = operation = new Operation(Stage.Closed, ++_revision);

        revision = operation.Revision;
        return true;
    }

    public bool TryOperate(EntityUid user, EntityUid patient, EntityUid tool, SurgeryStep step, uint revision)
    {
        if (!CanOperate(user, patient, tool, out var current, out var version) ||
            step != current || revision != version)
            return false;

        // Incisions are procedural state only. Cancellation and closure never undo treatment
        // or alter existing injuries. Invalidate simultaneous attempts before raising effects.
        switch (step)
        {
            case SurgeryStep.Incise:
                _operations[patient] = new Operation(Stage.Incised, ++_revision);
                return true;
            case SurgeryStep.Retract:
                _operations[patient] = new Operation(Stage.Retracted, ++_revision);
                return true;
            case SurgeryStep.StopBleeding:
                _operations[patient] = new Operation(Stage.Retracted, ++_revision);
                var blood = Comp<BloodstreamComponent>(patient);
                return _blood.TryModifyBleedAmount((patient, blood), -blood.BleedAmount);
            case SurgeryStep.Extract:
                _operations[patient] = new Operation(Stage.Retracted, ++_revision);
                return TryExtract(patient);
            case SurgeryStep.Close:
                return _operations.Remove(patient);
            default:
                return false;
        }
    }
}
