using System.Globalization;
using System.Linq;
using System.Text;
using Content.Server.GameTicking;
using Content.Server.Workstation.Diagnostics;
using Content.Server.Workstation.Jobs;
using Content.Server.Workstation.Surgery;
using Content.Shared.ActionBlocker;
using Content.Shared.Body;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Paper;
using Content.Shared.Verbs;
using Content.Shared.Workstation.Medical;
using Robust.Shared.Configuration;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.Medical;

/// <summary>One report per death, tied to the body even if its mind has left.</summary>
[RegisterComponent]
public sealed partial class AutopsyComponent : Component
{
    public TimeSpan? Death;
    public DoAfterId? Examination;
    public bool Reported;
}

public sealed partial class AutopsySystem : EntitySystem
{
    [Dependency] private OrganDiagnosticsSystem _diagnostics = default!;
    [Dependency] private MetaDataSystem _metadata = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private MedicalSpecialistAccessSystem _access = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private OrganAssessmentSystem _organs = default!;
    [Dependency] private PaperSystem _paper = default!;
    [Dependency] private ServerGameTicker _ticker = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<InitialBodyComponent, MobStateChangedEvent>(OnStateChanged);
        SubscribeLocalEvent<BodyComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs);
        SubscribeLocalEvent<AutopsyComponent, UnbuckledEvent>(OnUnbuckled);
        SubscribeLocalEvent<AutopsyComponent, DoAfterAttemptEvent<AutopsyDoAfterEvent>>(OnAttempt);
        SubscribeLocalEvent<AutopsyComponent, AutopsyDoAfterEvent>(OnExamined);
    }

    private void OnStateChanged(Entity<InitialBodyComponent> body, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
        {
            if (!_config.GetCVar(WorkstationJobCVars.MedicalSpecialistsEnabled))
                return;

            var record = EnsureComp<AutopsyComponent>(body);
            record.Death = _ticker.RoundDuration();
            record.Reported = false;
        }
        else if (args.OldMobState == MobState.Dead && TryComp<AutopsyComponent>(body, out var previous))
        {
            Interrupt(previous);
            previous.Death = null;
            previous.Reported = false;
        }
    }

    private void OnUnbuckled(Entity<AutopsyComponent> body, ref UnbuckledEvent args)
    {
        Interrupt(body.Comp);
    }

    private void Interrupt(AutopsyComponent record)
    {
        if (_doAfter.IsRunning(record.Examination))
            _doAfter.Cancel(record.Examination);
        record.Examination = null;
    }

    private void OnVerbs(Entity<BodyComponent> body, ref GetVerbsEvent<AlternativeVerb> args)
    {
        var actor = args.User;
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract || !CanStart(actor, body))
            return;

        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("ws-autopsy-verb"),
            Act = () => TryStart(actor, body),
        });
    }

    private bool CanStart(EntityUid actor, EntityUid patient)
    {
        return CanExamine(actor, patient, out _) &&
               (!TryComp<AutopsyComponent>(patient, out var record) || !_doAfter.IsRunning(record.Examination));
    }

    private bool CanExamine(EntityUid actor, EntityUid patient, out EntityUid table)
    {
        table = default;
        if (TerminatingOrDeleted(actor) || TerminatingOrDeleted(patient) ||
            !_mobs.IsDead(patient) || !HasComp<BodyComponent>(patient) || !HasComp<DamageableComponent>(patient) ||
            TryComp<AutopsyComponent>(patient, out var record) && record.Reported ||
            !TryComp<BuckleComponent>(patient, out var buckle) || buckle.BuckledTo is not { } bed ||
            TerminatingOrDeleted(bed) || !Transform(bed).Anchored || MetaData(bed).EntityPrototype?.ID != "OperatingTable")
            return false;

        table = bed;
        return _blocker.CanComplexInteract(actor) && _access.CanPerformAutopsy(actor) &&
               _blocker.CanInteract(actor, patient) && _interaction.InRangeAndAccessible(actor, patient);
    }

    public bool TryStart(EntityUid actor, EntityUid patient)
    {
        if (!CanStart(actor, patient))
            return false;

        // A body spawned already dead may not have a recorded time of death.
        var record = EnsureComp<AutopsyComponent>(patient);
        var args = new DoAfterArgs(EntityManager, actor, TimeSpan.FromSeconds(8),
            new AutopsyDoAfterEvent(), patient, target: patient)
        {
            AttemptFrequency = AttemptFrequency.EveryTick,
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
            CancelDuplicate = false,
        };
        if (!_doAfter.TryStartDoAfter(args, out var id))
            return false;

        record.Examination = id;
        return true;
    }

    private void OnAttempt(Entity<AutopsyComponent> body, ref DoAfterAttemptEvent<AutopsyDoAfterEvent> args)
    {
        if (!CanExamine(args.Event.User, body, out _))
            args.Cancel();
    }

    private void OnExamined(Entity<AutopsyComponent> body, ref AutopsyDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Target != body.Owner ||
            !CanExamine(args.User, body, out var table))
            return;

        args.Handled = true;
        body.Comp.Reported = true;
        body.Comp.Examination = null;
        var report = BuildReport(body, args.User);
        var sheet = SpawnAttachedTo("Paper", Transform(table).Coordinates);
        _metadata.SetEntityName(sheet, Loc.GetString("ws-autopsy-item"));
        var paper = Comp<PaperComponent>(sheet);
        paper.EditingDisabled = true;
        _paper.SetContent((sheet, paper), report);
    }

    private string BuildReport(Entity<AutopsyComponent> body, EntityUid actor)
    {
        var damage = _damage.GetPositiveDamage((body.Owner, Comp<DamageableComponent>(body)));
        var injuries = damage.DamageDict.OrderByDescending(pair => pair.Value)
            .Select(pair => $"{ProtoMan.Index(pair.Key).LocalizedName} ({pair.Value.Double().ToString("0.##", Loc.DefaultCulture)})");
        var assessment = _organs.Assess(body);
        var unknown = Loc.GetString("ws-autopsy-unknown");
        var species = ProtoMan.TryIndex<SpeciesPrototype>(assessment.Species, out var prototype)
            ? Loc.GetString(prototype.Name)
            : unknown;
        return Loc.GetString("ws-autopsy-report",
            ("patient", Field(Name(body))), ("species", species),
            ("death", body.Comp.Death is { } time ? Clock(time) : unknown),
            ("exam", Clock(_ticker.RoundDuration())),
            ("damage", damage.Empty ? Loc.GetString("ws-autopsy-none") : string.Join(", ", injuries)),
            ("present", assessment.Supported ? _diagnostics.FormatList(assessment, assessment.Present) : unknown),
            ("missing", _diagnostics.FormatMissing(assessment)),
            ("author", Field(Name(actor))));
    }

    private static string Clock(TimeSpan time) => time.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

    private static string Field(string value)
    {
        var text = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            text.Append(char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? ' ' : c);
        }
        return FormattedMessage.EscapeText(text.ToString());
    }
}
