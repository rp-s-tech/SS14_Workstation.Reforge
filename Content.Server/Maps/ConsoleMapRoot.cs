using System.Diagnostics.CodeAnalysis;
using System.IO;
using Robust.Shared.Console;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Utility;

namespace Content.Server.Maps;

/// <summary>
/// Let the original loadmap/loadgrid commands read the same overrides as the game.
/// Robust checks permissions before raising AnyCommandExecuted, then validates
/// arguments and opens the file synchronously. No map is written to user data.
/// </summary>
internal sealed class ConsoleMapRoot(IConsoleHost console, IEntitySystemManager systems, IResourceManager resources)
    : IContentRoot
{
    public static readonly ResPath Prefix = new("/_WorkstationConsole");

    private sealed record Request(ResPath Key, string Original, string[] Arguments);
    private Request? _pending;

    public void Mount() => console.AnyCommandExecuted += OnCommand;

    private void OnCommand(IConsoleShell shell, string command, string raw, string[] args)
    {
        if (command is not ("loadmap" or "loadgrid"))
            return;

        // A command rejected by the engine before opening the file leaves no map data behind.
        _pending = null;
        if (args.Length is < 2 or > 6)
            return;

        var source = new ResPath(args[1]).ToRootedPath();
        if (!MapOverrideSystem.TryGetOverridePath(resources, source, out var path) ||
            !resources.ContentFileExists(path) || !resources.ContentFileExists(source))
            return;

        var key = new ResPath($"{Guid.NewGuid():N}.yml");
        _pending = new Request(key, args[1], args);
        args[1] = (Prefix / key).ToString();
    }

    public bool TryGetFile(ResPath relPath, [NotNullWhen(true)] out Stream? stream)
    {
        stream = null;
        if (_pending is not { } request || request.Key != relPath)
            return false;

        _pending = null;
        // The command already captured its ResPath. Keep its confirmation message readable.
        request.Arguments[1] = request.Original;
        var source = new ResPath(request.Original).ToRootedPath();
        if (!systems.GetEntitySystem<MapLoaderSystem>().TryReadFile(source, out var data))
            return false;

        systems.GetEntitySystem<MapOverrideSystem>().ApplyOverrides(source, data);
        var buffer = new MemoryStream();
        using (var writer = new StreamWriter(buffer, EncodingHelpers.UTF8, leaveOpen: true))
            data.Write(writer);
        buffer.Position = 0;
        stream = buffer;
        return true;
    }

    public bool FileExists(ResPath relPath) => _pending?.Key == relPath;
    public IEnumerable<ResPath> FindFiles(ResPath path) => [];
    public IEnumerable<string> GetRelativeFilePaths() => [];
}
