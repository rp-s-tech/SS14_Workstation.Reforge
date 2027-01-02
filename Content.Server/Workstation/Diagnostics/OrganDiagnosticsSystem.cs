using System.Linq;
using Content.Server.Chat.Managers;
using Content.Server.Workstation.Medical;
using Content.Server.Workstation.Surgery;
using Content.Shared.ActionBlocker;
using Content.Shared.Body;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Medical.HealthAnalyzer;
using Content.Shared.Verbs;
using Robust.Shared.Player;

namespace Content.Server.Workstation.Diagnostics;

public sealed partial class OrganDiagnosticsSystem : EntitySystem
{
    [Dependency] private MedicalSpecialistAccessSystem _access = default!;
    [Dependency] private OrganAssessmentSystem _organs = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private IChatManager _chat = default!;

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<HealthAnalyzerComponent> scanner, ref GetVerbsEvent<UtilityVerb> args)
    {
        var user = args.User;
        var patient = args.Target;
        if (!args.CanAccess || !args.CanInteract || !args.CanComplexInteract ||
            !HasComp<BodyComponent>(patient) || _hands.GetActiveItem(user) != scanner.Owner ||
            !_access.CanDiagnose(user))
            return;

        args.Verbs.Add(new UtilityVerb
        {
            Text = Loc.GetString("workstation-diagnostics-verb"),
            IconEntity = GetNetEntity(scanner),
            DoContactInteraction = false,
            Act = () => TryDiagnose(user, patient),
        });
    }

    public bool TryDiagnose(EntityUid actor, EntityUid patient)
    {
        if (!HasComp<BodyComponent>(patient) || !_access.CanDiagnose(actor) ||
            _hands.GetActiveItem(actor) is not { } scanner || !HasComp<HealthAnalyzerComponent>(scanner) ||
            !_blocker.CanUseHeldEntity(actor, scanner) || !_blocker.CanInteract(actor, patient) ||
            !_blocker.CanComplexInteract(actor) || !_interaction.InRangeAndAccessible(actor, patient))
            return false;

        // A missing vital organ can preclude surgery. It must still be reported.
        var assessment = _organs.Assess(patient);
        if (TryComp<ActorComponent>(actor, out var player))
        {
            var message = assessment.Supported
                ? FormatReport(patient, assessment)
                : Loc.GetString("workstation-diagnostics-unsupported");
            _chat.DispatchServerMessage(player.PlayerSession, message, suppressLog: true);
        }

        return assessment.Supported;
    }

    public string FormatList(OrganAssessment assessment, IReadOnlyList<string> categories)
    {
        if (categories.Count == 0)
            return Loc.GetString("workstation-diagnostics-none");

        return string.Join(", ", categories.Select(category =>
            category == "Brain" && assessment.Species == "SlimePerson"
                ? Loc.GetString("workstation-organ-slime-core")
                : Loc.GetString($"workstation-organ-{category.ToLowerInvariant()}")));
    }

    public string FormatMissing(OrganAssessment assessment)
    {
        if (!assessment.Supported)
            return Loc.GetString("workstation-diagnostics-unsupported");

        return assessment.Missing.Count == 0
            ? Loc.GetString("workstation-diagnostics-complete")
            : Loc.GetString("workstation-diagnostics-missing", ("organs", FormatList(assessment, assessment.Missing)));
    }

    public string FormatReport(EntityUid patient, OrganAssessment assessment)
    {
        return Loc.GetString("workstation-diagnostics-report",
            ("patient", Identity.Entity(patient, EntityManager)),
            ("missing", FormatMissing(assessment)),
            ("present", FormatList(assessment, assessment.Present)));
    }
}
