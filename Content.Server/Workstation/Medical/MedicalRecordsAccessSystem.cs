using Content.Server.Power.Components;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.ActionBlocker;
using Content.Shared.Interaction;
using Content.Shared.Power.Components;
using Content.Shared.Verbs;
using Content.Shared.Workstation.Medical;
using Robust.Server.GameObjects;
using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Medical;

[CVarDefs]
public static class MedicalRecordsCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.medical_records_enabled", true, CVar.SERVERONLY);
}

public sealed partial class MedicalRecordsAccessSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private AccessReaderSystem _reader = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;

    private const MedicalRecordsConsoleKey Key = MedicalRecordsConsoleKey.Key;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<UIPowerStateComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<MedicalRecordsConsoleComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs);
        SubscribeLocalEvent<MedicalRecordsConsoleComponent, BoundUserInterfaceMessageAttempt>(OnMessageAttempt);
        SubscribeLocalEvent<MedicalRecordsConsoleComponent, BoundUserInterfaceCheckRangeEvent>(OnRangeCheck);
    }

    private void OnMapInit(Entity<UIPowerStateComponent> ent, ref MapInitEvent args)
    {
        if (!_config.GetCVar(MedicalRecordsCVars.Enabled) ||
            MetaData(ent).EntityPrototype?.ID is not ("ComputerMedicalRecords" or "ComputerCrewMonitoring"))
            return;

        // The records computer has no UI by default. Keep the crew monitor's existing UI and primary action.
        var ui = EnsureComp<UserInterfaceComponent>(ent);
        EnsureComp<MedicalRecordsConsoleComponent>(ent);
        _ui.SetUi((ent.Owner, ui), Key, new InterfaceData("MedicalRecordsConsoleBoundUserInterface"));
    }

    private void OnVerbs(EntityUid uid, MedicalRecordsConsoleComponent component, GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !CanUse(uid, args.User))
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("ws-medical-records-open"),
            Act = () =>
            {
                if (CanUse(uid, args.User))
                    _ui.TryOpenUi(uid, Key, args.User);
            },
        });
    }

    private void OnMessageAttempt(Entity<MedicalRecordsConsoleComponent> ent, ref BoundUserInterfaceMessageAttempt args)
    {
        if (Equals(args.UiKey, Key) && args.Message is OpenBoundInterfaceMessage && !CanUse(ent.Owner, args.Actor))
            args.Cancel();
    }

    private void OnRangeCheck(Entity<MedicalRecordsConsoleComponent> ent, ref BoundUserInterfaceCheckRangeEvent args)
    {
        if (Equals(args.UiKey, Key) && !CanUse(ent.Owner, args.Actor.Owner))
            args.Result = BoundUserInterfaceRangeResult.Fail;
    }

    public bool CanUse(EntityUid console, EntityUid actor)
    {
        return !TerminatingOrDeleted(console) && !TerminatingOrDeleted(actor) &&
            HasComp<MedicalRecordsConsoleComponent>(console) &&
            TryComp(console, out ApcPowerReceiverComponent? receiver) && receiver.Powered &&
            Transform(console).Anchored && _blocker.CanInteract(actor, console) &&
            _interaction.InRangeUnobstructed(actor, console, range: 2f) &&
            _reader.FindAccessTags(actor).Contains("Medical") &&
            (!TryComp(console, out AccessReaderComponent? reader) || _reader.IsAllowed(actor, console, reader));
    }
}
