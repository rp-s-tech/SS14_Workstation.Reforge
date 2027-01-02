using Content.Shared.Body.Components;
using Content.Server.Popups;
using Content.Shared.DoAfter;
using Content.Shared.Verbs;
using Content.Shared.Workstation.Surgery;

namespace Content.Server.Workstation.Surgery;

public sealed partial class SurgerySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private PopupSystem _popup = default!;

    private void InitializeVerbs()
    {
        SubscribeLocalEvent<BloodstreamComponent, GetVerbsEvent<Verb>>(OnGetSurgeryVerbs);
        SubscribeLocalEvent<BloodstreamComponent, DoAfterAttemptEvent<SurgeryDoAfterEvent>>(OnSurgeryAttempt);
        SubscribeLocalEvent<BloodstreamComponent, SurgeryDoAfterEvent>(OnSurgeryFinished);
    }

    private void OnGetSurgeryVerbs(EntityUid patient, BloodstreamComponent component, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract || args.Using is not { } tool ||
            !CanOperate(args.User, patient, tool, out var step, out var revision))
            return;

        var key = StepKey(step);

        // Surgery is an explicit menu action. Leave normal tool use and alt-click intact.
        var user = args.User;
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString($"workstation-surgery-verb-{key}"),
            Message = Loc.GetString($"workstation-surgery-hint-{key}"),
            IconEntity = GetNetEntity(tool),
            Act = () => StartSurgeryStep(user, patient, tool, step, revision),
        });
    }

    private static string StepKey(SurgeryStep step) => step switch
        {
            SurgeryStep.Incise => "incise",
            SurgeryStep.Retract => "retract",
            SurgeryStep.StopBleeding => "stop-bleeding",
            SurgeryStep.Extract => "extract",
            SurgeryStep.Close => "close",
            _ => throw new ArgumentOutOfRangeException(nameof(step)),
        };

    private void StartSurgeryStep(EntityUid user, EntityUid patient, EntityUid tool, SurgeryStep step, uint revision)
    {
        if (!CanOperate(user, patient, tool, out var current, out var version) || current != step || version != revision)
            return;

        var ev = new SurgeryDoAfterEvent(step, revision);
        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, 3f, ev, patient, patient, tool)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            AttemptFrequency = AttemptFrequency.EveryTick,
            DuplicateCondition = DuplicateConditions.SameEvent,
        });
    }

    private void OnSurgeryAttempt(EntityUid patient, BloodstreamComponent component, DoAfterAttemptEvent<SurgeryDoAfterEvent> args)
    {
        var action = args.DoAfter.Args;
        if (action.Target != patient || action.Used is not { } tool ||
            !CanOperate(action.User, patient, tool, out var step, out var revision) ||
            step != args.Event.Step || revision != args.Event.Revision)
            args.Cancel();
    }

    private void OnSurgeryFinished(EntityUid patient, BloodstreamComponent component, SurgeryDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Target != patient || args.Used is not { } tool)
            return;

        args.Handled = TryOperate(args.User, patient, tool, args.Step, args.Revision);
        if (args.Handled)
            _popup.PopupEntity(Loc.GetString($"workstation-surgery-done-{StepKey(args.Step)}"), patient, args.User);
    }
}
