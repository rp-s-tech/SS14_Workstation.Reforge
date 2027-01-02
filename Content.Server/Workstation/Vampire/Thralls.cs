using Content.Server.Administration.Managers;
using Content.Server.Antag;
using Content.Shared.Antag;
using Content.Shared.Humanoid;
using Content.Shared.Mind;
using Content.Shared.Mindshield;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.Vampire;

public sealed partial class VampireSystem
{
    [Dependency] private ServerAntagSelectionSystem _thrallSelection = default!;
    [Dependency] private SharedRoleSystem _thrallRoles = default!;
    [Dependency] private IPrototypeManager _thrallPrototypes = default!;
    [Dependency] private IBanManager _thrallBans = default!;
    [Dependency] private MindShieldSystem _thrallShields = default!;

    private const int ThrallCost = 40;
    private static readonly ProtoId<AntagSpecifierPrototype> ThrallRestrictions = "WorkstationVampire";
    private static readonly ProtoId<AntagPrototype> ThrallAntag = "WorkstationThrall";
    private static readonly EntProtoId<MindRoleComponent> ThrallMindRole = "MindRoleWorkstationThrall";

    private bool Bind(EntityUid actor, EntityUid target, VampireComponent vampire, bool apply)
    {
        if (actor == target || vampire.Thrall != null || vampire.Blood < ThrallCost ||
            !vampire.Victims.Contains(target) || !HasComp<HumanoidProfileComponent>(target) ||
            !_mobs.IsAlive(target) || HasComp<VampireComponent>(target) || HasComp<VampireThrallComponent>(target) ||
            !_minds.TryGetMind(target, out var mindId, out var mind) ||
            mind.OwnedEntity != target || mind.IsVisitingEntity || _thrallRoles.MindIsAntagonist(mindId))
            return false;

        // Implants and equipment relay their protection without adding a component to the body.
        _thrallShields.GetMindshieldStatus(target, out var shielded, out _);
        if (shielded)
            return false;

        // Use the round's restrictions even for disconnected crew with a mind but no session.
        var spec = _thrallPrototypes.Index(ThrallRestrictions);
        if (!_thrallSelection.IsEntityValid(target, spec) ||
            _holyJobs.MindTryGetJob(mindId, out var job) &&
            (spec.JobBlacklist?.Contains(job) == true || spec.JobWhitelist?.Contains(job) == false))
            return false;

        if (mind.UserId is { } userId &&
            _thrallBans.GetAntagBans(userId)?.Contains(ThrallAntag) == true)
            return false;

        if (!apply)
            return true;

        _thrallRoles.MindAddRole(mindId, ThrallMindRole, mind, silent: true);
        if (!_thrallRoles.MindIsAntagonist(mindId))
            return false;

        var thrall = AddComp<VampireThrallComponent>(target);
        thrall.Master = actor;
        thrall.Mind = mindId;
        vampire.Thrall = target;
        vampire.Blood -= ThrallCost;
        ShowStatus(actor);

        if (TryComp<ActorComponent>(target, out var player))
            _thrallSelection.SendBriefing(player.PlayerSession,
                Loc.GetString("ws-thrall-bound", ("master", FormattedMessage.EscapeText(MetaData(actor).EntityName))),
                Color.Plum, null);

        return true;
    }

    private void Release(EntityUid target)
    {
        if (!TryComp<VampireThrallComponent>(target, out var thrall))
            return;

        if (TryComp<VampireComponent>(thrall.Master, out var vampire) && vampire.Thrall == target)
            vampire.Thrall = null;

        // A transplant or respawn can leave the original body with another player's mind.
        var mindId = thrall.Mind;
        if (!TerminatingOrDeleted(target))
            RemComp<VampireThrallComponent>(target);
        if (TerminatingOrDeleted(mindId) || !TryComp<MindComponent>(mindId, out var mind))
            return;

        if (_thrallRoles.MindRemoveRole((mindId, mind), ThrallMindRole) &&
            TryComp<ActorComponent>(mind.OwnedEntity, out var player))
            _thrallSelection.SendBriefing(player.PlayerSession, Loc.GetString("ws-thrall-released"), Color.Plum, null);
    }
}
