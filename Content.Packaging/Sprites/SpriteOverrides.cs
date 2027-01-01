using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Content.Packaging.Sprites;

/// <summary>Resolves a sparse texture layer. Inputs are never modified or mounted in a release.</summary>
internal sealed class SpriteOverrides
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
    private readonly HashSet<string> _owners = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<object> _report = [];
    private readonly List<object> _pngCredits = [];
    private readonly string _original;
    private readonly string _overrides;
    private static readonly JsonSerializerOptions Output = new() { WriteIndented = true };

    internal IReadOnlyDictionary<string, byte[]> Files => _files;

    public SpriteOverrides(string contentDir)
    {
        var root = Path.GetFullPath(Path.Combine(contentDir, "."));
        _original = Path.Combine(root, "Resources", "Textures");
        _overrides = Path.Combine(root, "SpriteOverrides");
        if (!Directory.Exists(_overrides))
            return;

        var groups = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(_overrides, "groups"), "*.json").Order(StringComparer.Ordinal))
        {
            var group = ReadJson(File.ReadAllBytes(file), file);
            Fields(group, file, "version", "id", "dependsOn", "sprites");
            var id = Required(group, "id");
            if (group["version"]?.GetValue<int>() != 1 || id != Path.GetFileNameWithoutExtension(file)
                || !groups.TryAdd(id, group))
                throw new InvalidDataException($"Invalid sprite group {file}");
        }

        var active = new HashSet<string>();
        var loaded = new HashSet<string>();
        foreach (var id in groups.Keys)
            Load(id);

        void Load(string id)
        {
            if (loaded.Contains(id))
                return;
            if (!groups.TryGetValue(id, out var group) || !active.Add(id))
                throw new InvalidDataException($"Missing or cyclic sprite group: {id}");
            foreach (var dependency in group["dependsOn"]!.AsArray())
                Load(dependency!.GetValue<string>());

            foreach (var entry in group["sprites"]!.AsArray())
            {
                var asset = entry!.AsObject();
                var path = Required(asset, "path");
                try
                {
                    Apply(id, path, asset);
                }
                catch (Exception e)
                {
                    throw new InvalidDataException($"Sprite group {id}, {path}: {e.Message}", e);
                }
            }

            active.Remove(id);
            loaded.Add(id);
        }
    }

    private static void Fields(JsonObject obj, string context, params string[] allowed)
    {
        foreach (var (name, _) in obj)
        {
            if (!allowed.Contains(name))
                throw new InvalidDataException($"{context}: unknown field {name}");
        }
    }

    private static string Required(JsonObject obj, string key) =>
        obj[key]?.GetValue<string>() is { } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidDataException($"Missing {key}");

    private static JsonObject ReadJson(byte[] data, string file)
    {
        var node = JsonNode.Parse(data, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false });
        return node as JsonObject ?? throw new InvalidDataException($"Expected JSON object in {file}");
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static void CheckHash(string file, byte[] bytes, string expected)
    {
        var actual = Hash(bytes);
        if (!actual.Equals(expected, StringComparison.Ordinal))
            throw new InvalidDataException($"{file}: expected SHA256 {expected}, found {actual}");
    }

    // Resolve each segment against its real spelling, including on Windows.
    private static string Resolve(string root, string path)
    {
        var current = root;
        foreach (var segment in path.Split('/'))
        {
            if (segment is "" or "." or ".." || segment.EndsWith(' ') || segment.EndsWith('.')
                || segment.IndexOfAny(['\\', ':', '*', '?', '\0']) >= 0)
                throw new InvalidDataException($"Invalid path {path}");
            var found = Directory.EnumerateFileSystemEntries(current, segment)
                .SingleOrDefault(p => Path.GetFileName(p) == segment);
            if (found == null || File.GetAttributes(found).HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidDataException($"Missing, linked or incorrectly cased path {path}");
            current = found;
        }

        return current;
    }

    private void Apply(string group, string path, JsonObject asset)
    {
        var source = Required(asset, "source");
        var license = Required(asset, "license");
        var credit = Required(asset, "copyright");
        if (asset["consumers"] is not JsonArray { Count: > 0 } consumers
            || consumers.Any(c => string.IsNullOrWhiteSpace(c?.GetValue<string>())))
            throw new InvalidDataException("Expected consumer IDs");

        if (path.EndsWith(".png", StringComparison.Ordinal) && !path.Contains(".rsi/", StringComparison.OrdinalIgnoreCase))
        {
            Fields(asset, path, "path", "source", "license", "copyright", "consumers", "sha256", "baseSha256", "localizedFrom");
            var sourcePath = path;
            if (asset.ContainsKey("localizedFrom"))
            {
                sourcePath = Required(asset, "localizedFrom");
                if (!sourcePath.EndsWith(".png", StringComparison.Ordinal) || path != sourcePath[..^4] + "-ru.png"
                    || File.Exists(Path.Combine(_original, path)))
                    throw new InvalidDataException("Invalid or colliding localized texture");
            }

            var png = File.ReadAllBytes(Resolve(_original, sourcePath));
            CheckHash(path, png, Required(asset, "baseSha256"));
            var replacement = Replacement(path, asset);
            if (SpriteValidation.Dimensions(png) != SpriteValidation.Dimensions(replacement))
                throw new InvalidDataException("Standalone PNG size changed");
            _files.Add(path, replacement);
            _pngCredits.Add(new { path, source, license, copyright = credit });
            _report.Add(new { group, path, source, license, credit, consumers });
            return;
        }

        Fields(asset, path, "path", "source", "license", "baseLicense", "copyright", "consumers", "baseMetaSha256", "expectedHeader", "states");
        if (!path.EndsWith(".rsi", StringComparison.Ordinal) || asset["states"] is not JsonArray { Count: > 0 } patches)
            throw new InvalidDataException("Expected a non-empty RSI patch");
        var original = Resolve(_original, path);
        var key = path + "/meta.json";
        var raw = File.ReadAllBytes(Resolve(original, "meta.json"));
        var upstream = ReadJson(raw, key);
        var header = upstream.DeepClone().AsObject();
        header.Remove("states");
        header.Remove("copyright");
        header.Remove("license");
        var baseLicense = asset.ContainsKey("baseLicense") ? Required(asset, "baseLicense") : license;
        if (!JsonNode.DeepEquals(header, asset["expectedHeader"])
            || Required(upstream, "license") != baseLicense)
            throw new InvalidDataException("Upstream header or license changed");
        var baseHash = Hash(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(raw).Replace("\r\n", "\n")));
        var expected = Required(asset, "baseMetaSha256");
        if (expected.Length != 64 || !expected.All(char.IsAsciiHexDigit))
            throw new InvalidDataException("Invalid baseMetaSha256");
        // Drift in unrelated states is OK. Check every field we actually own below.
        var meta = _files.TryGetValue(key, out var merged) ? ReadJson(merged, key) : upstream;
        var states = meta["states"]!.AsArray();
        // Only a complete replacement may carry a different license. Fail on
        // upstream additions instead of silently relabeling inherited artwork.
        if (baseLicense != license)
        {
            var replaced = patches.Where(p => p!["sha256"] != null)
                .Select(p => Required(p!.AsObject(), "name")).ToHashSet(StringComparer.Ordinal);
            if (merged != null || states.Any(s => !replaced.Contains(Required(s!.AsObject(), "name"))))
                throw new InvalidDataException("A license change requires replacing the entire RSI");
            meta["license"] = license;
        }
        else if (Required(meta, "license") != license)
            throw new InvalidDataException("Conflicting licenses for the same RSI");
        var changed = new List<string>();
        foreach (var patchNode in patches)
        {
            var patch = patchNode!.AsObject();
            Fields(patch, path, "name", "baseSha256", "sha256", "baseState", "state", "add");
            var name = Required(patch, "name");
            if (name.Contains('/') || name.Contains('\\'))
                throw new InvalidDataException($"Invalid state {name}");
            var pngPath = $"{path}/{name}.png";
            if (!_owners.Add(pngPath))
                throw new InvalidDataException($"Duplicate override {pngPath}");

            var old = states.SingleOrDefault(s => s!["name"]!.GetValue<string>() == name);
            var add = patch["add"]?.GetValue<bool>() ?? false;
            if (add)
            {
                if (old != null || patch.ContainsKey("baseState") || patch.ContainsKey("baseSha256")
                    || !patch.ContainsKey("state") || !patch.ContainsKey("sha256")
                    || File.Exists(Path.Combine(original, name + ".png")))
                    throw new InvalidDataException($"Invalid or colliding addition {name}");
            }
            else
            {
                if (old == null || !JsonNode.DeepEquals(old, patch["baseState"]))
                    throw new InvalidDataException($"Upstream state changed or missing: {name}");
                var png = File.ReadAllBytes(Resolve(original, name + ".png"));
                CheckHash(pngPath, png, Required(patch, "baseSha256"));
                if (!patch.ContainsKey("sha256") && !patch.ContainsKey("state"))
                    throw new InvalidDataException($"Empty patch {name}");
            }

            if (patch.ContainsKey("sha256"))
                _files.Add(pngPath, Replacement(pngPath, patch));
            if (patch.ContainsKey("state"))
            {
                var state = patch["state"]!.AsObject();
                if (Required(state, "name") != name)
                    throw new InvalidDataException($"Cannot rename {name}");
                if (add)
                    states.Add(state.DeepClone());
                else
                    states[states.IndexOf(old)] = state.DeepClone();
            }

            changed.Add(name);
        }

        meta["copyright"] = $"{Required(meta, "copyright")}\n{string.Join(", ", changed)} — {credit} ({source})";
        SpriteValidation.Validate(path, meta, name => _files.TryGetValue($"{path}/{name}.png", out var image)
            ? image : File.ReadAllBytes(Resolve(original, name + ".png")));
        _files[key] = JsonSerializer.SerializeToUtf8Bytes(meta, Output);
        _report.Add(new { group, path, source, license, credit, consumers, changed, baseHash, upstreamChanged = expected != baseHash });
    }

    private byte[] Replacement(string path, JsonObject patch)
    {
        var bytes = File.ReadAllBytes(Resolve(_overrides, "files/" + path));
        CheckHash(path, bytes, Required(patch, "sha256"));
        return bytes;
    }

    public void Inject(Robust.Packaging.AssetProcessing.AssetPass pass, CancellationToken cancel)
    {
        // Compiled RSIs carry their metadata. Standalone PNGs need a separate credit record.
        if (_pngCredits.Count != 0)
            pass.InjectFileFromMemory("Credits/TextureSources.json", JsonSerializer.SerializeToUtf8Bytes(_pngCredits));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(_original, "*", SearchOption.AllDirectories))
        {
            cancel.ThrowIfCancellationRequested();
            var path = Path.GetRelativePath(_original, file).Replace('\\', '/');
            if (_files.ContainsKey(path))
                continue;
            if (!seen.Add(path))
                throw new InvalidDataException($"Duplicate texture {path}");
            pass.InjectFileFromDisk("Textures/" + path, file);
        }

        foreach (var (path, data) in _files)
        {
            if (!seen.Add(path))
                throw new InvalidDataException($"Duplicate texture {path}");
            pass.InjectFileFromMemory("Textures/" + path, data);
        }
    }

    // Publish a fresh tree. Only the two MSBuild-owned overlay folders may be refreshed in place.
    public void Stage(string output, bool overlay)
    {
        var dest = Path.GetFullPath(output);
        var parent = Path.GetDirectoryName(dest) ?? throw new InvalidDataException("Expected a stage directory");
        if (overlay && dest != Path.GetFullPath("Content.Client/obj/SpriteMount/Layer")
            && dest != Path.GetFullPath("Content.Server/obj/SpriteMount/Layer"))
            throw new InvalidDataException("Expected the development sprite layer directory");
        if (!overlay && (Directory.Exists(dest) || File.Exists(dest)))
            throw new InvalidDataException("Use a new empty stage path outside Resources");
        var resources = Directory.GetParent(_original)!.FullName;
        foreach (var root in new[] { resources, _overrides })
            if ((dest + Path.DirectorySeparatorChar).StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Stage output cannot be in the source tree");
        Directory.CreateDirectory(parent);
        var temp = Path.Combine(parent, ".sprites-" + Guid.NewGuid().ToString("N"));
        var prepared = overlay ? temp : Path.Combine(temp, "Resources");
        Directory.CreateDirectory(prepared);
        try
        {
            if (!overlay)
            {
                foreach (var file in Directory.EnumerateFiles(resources, "*", SearchOption.AllDirectories))
                {
                    var path = Path.GetRelativePath(resources, file).Replace('\\', '/');
                    if (path.StartsWith("Textures/", StringComparison.Ordinal) && _files.ContainsKey(path[9..]))
                        continue;
                    var target = Path.Combine(prepared, path);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target);
                }
            }

            foreach (var (name, data) in _files)
            {
                var target = Path.Combine(prepared, "Textures", name);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllBytes(target, data);
            }

            var report = new
            {
                sprites = _report,
                files = _files.Select(f => new { path = f.Key, bytes = f.Value.Length, sha256 = Hash(f.Value) })
            };
            if (!overlay)
                File.WriteAllBytes(Path.Combine(temp, "sprite-report.json"), JsonSerializer.SerializeToUtf8Bytes(report, Output));
            if (overlay && Directory.Exists(dest))
            {
                if (File.GetAttributes(dest).HasFlag(FileAttributes.ReparsePoint))
                    throw new InvalidDataException("Unexpected linked layer");
                Directory.Delete(dest, true);
            }
            Directory.Move(temp, dest);
        }
        finally
        {
            if (Directory.Exists(temp))
                Directory.Delete(temp, true);
        }
    }
}
