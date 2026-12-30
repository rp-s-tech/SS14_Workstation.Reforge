using Content.Server.Administration;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Administration;
using Robust.Shared.Toolshed;

namespace Content.Server.Access;

[ToolshedCommand, AdminCommand(AdminFlags.Mapping)]
public sealed class AddAccessLogCommand : ToolshedCommand
{
    [CommandImplementation]
    public void AddAccessLog(IInvocationContext ctx, EntityUid input, float seconds, string accessor)
    {
        var accessReader = EnsureComp<AccessReaderComponent>(input);

        var accessLogCount = accessReader.AccessLog.Count;
        if (accessLogCount >= accessReader.AccessLogLimit)
            ctx.WriteLine(Loc.GetString("ws-cmd-access-limit",
                ("count", accessLogCount - accessReader.AccessLogLimit + 1)));

        var accessTime = TimeSpan.FromSeconds(seconds);
        EntityManager.System<AccessReaderSystem>().LogAccess((input, accessReader), accessor, accessTime, true);
        ctx.WriteLine(Loc.GetString("ws-cmd-access-added",
            ("entity", input.ToString()),
            ("time", accessTime.ToString()),
            ("accessor", accessor)));
    }

    [CommandImplementation]
    public void AddAccessLogPiped(IInvocationContext ctx, [PipedArgument] EntityUid input, float seconds, string accessor)
    {
        AddAccessLog(ctx, input, seconds, accessor);
    }
}
