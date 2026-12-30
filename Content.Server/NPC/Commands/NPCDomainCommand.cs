using Content.Server.Administration;
using Content.Server.NPC.HTN;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server.NPC.Commands;

/// <summary>
/// Lists out the domain of a particular HTN compound task.
/// </summary>
[AdminCommand(AdminFlags.Debug)]
public sealed partial class NPCDomainCommand : IConsoleCommand
{
    [Dependency] private IEntitySystemManager _sysManager = default!;
    [Dependency] private IPrototypeManager _protoManager = default!;

    public string Command => "npcdomain";
    public string Description => Loc.GetString("ws-cmd-npcdomain-desc");
    public string Help => Loc.GetString("ws-cmd-npcdomain-help", ("command", Command));

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-need-exactly-one-argument"));
            return;
        }

        if (!_protoManager.HasIndex<HTNCompoundPrototype>(args[0]))
        {
            shell.WriteError(Loc.GetString("ws-cmd-npcdomain-missing", ("task", args[0])));
            return;
        }

        var htnSystem = _sysManager.GetEntitySystem<HTNSystem>();

        foreach (var line in htnSystem.GetDomain(new HTNCompoundTask {Task = args[0]}).Split("\n"))
        {
            shell.WriteLine(line);
        }
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length > 1)
            return CompletionResult.Empty;

        return CompletionResult.FromHintOptions(
            CompletionHelper.PrototypeIDs<HTNCompoundPrototype>(proto: _protoManager),
            Loc.GetString("ws-cmd-npcdomain-hint"));
    }
}
