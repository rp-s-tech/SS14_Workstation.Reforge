using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.IO;
using System.Linq;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.Server.Maps;

/// <summary>Apply Workstation changes to the parsed map before prototype migration and entity creation.</summary>
public sealed partial class MapOverrideSystem : EntitySystem
{
    [Dependency] private IResourceManager _resources = default!;

    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private SharedMapSystem _maps = default!;

    // Keep Robust's file resolution, migration, validation and initialization.
    // Only the parsed data passed to its public loader changes.
    public bool TryLoadGeneric(ResPath file, [NotNullWhen(true)] out LoadResult? result, MapLoadOptions options)
    {
        result = null;
        if (!_loader.TryReadFile(file.ToRootedPath(), out var data))
            return false;

        if (!options.DeserializationOptions.StoreYamlUids)
            ApplyOverrides(file, data);

        return _loader.TryLoadGeneric(data, file.ToString(), out result, options);
    }

    internal static bool TryGetOverridePath(IResourceManager resources, ResPath file, out ResPath path)
    {
        var source = file.ToRootedPath().ToString();
        const string prefix = "/Maps/";
        path = default;
        if (!source.StartsWith(prefix, StringComparison.Ordinal) || source.Contains("..") ||
            resources.UserData.Exists(file.ToRootedPath()))
            return false;

        path = new ResPath("/MapOverrides/" + source[prefix.Length..]);
        return true;
    }

    internal void ApplyOverrides(ResPath file, MappingDataNode data)
    {
        if (!TryGetOverridePath(_resources, file, out var path) ||
            !_resources.TryContentFileRead(path, out var stream))
            return;

        using var reader = new StreamReader(stream, EncodingHelpers.UTF8);
        var overrides = (SequenceDataNode) DataNodeParser.ParseYamlStream(reader).Single().Root;
        var skipped = Apply(data, overrides);
        if (skipped.Count != 0)
            Log.Warning($"{path}: skipped stale overrides for map UIDs {string.Join(", ", skipped)}");
    }

    private static MapLoadOptions Options(FileCategory category, DeserializationOptions? options,
        Vector2 offset, Angle rot) => new()
    {
        ExpectedCategory = category,
        DeserializationOptions = options ?? DeserializationOptions.Default,
        Offset = offset,
        Rotation = rot,
    };

    public bool TryLoadGrid(MapId map, ResPath file, [NotNullWhen(true)] out Entity<MapGridComponent>? grid,
        DeserializationOptions? options = null, Vector2 offset = default, Angle rot = default)
    {
        grid = null;
        var opts = Options(FileCategory.Grid, options, offset, rot);
        opts.MergeMap = map;
        if (!TryLoadGeneric(file, out var result, opts))
            return false;

        if (result.Grids.Count != 1)
        {
            _loader.Delete(result);
            return false;
        }

        grid = result.Grids.Single();
        return true;
    }

    public bool TryLoadMap(ResPath file, [NotNullWhen(true)] out Entity<MapComponent>? map,
        [NotNullWhen(true)] out HashSet<Entity<MapGridComponent>>? grids,
        DeserializationOptions? options = null, Vector2 offset = default, Angle rot = default)
    {
        map = null;
        grids = null;
        if (!TryLoadGeneric(file, out var result, Options(FileCategory.Map, options, offset, rot)))
            return false;

        if (result.Maps.Count != 1)
        {
            _loader.Delete(result);
            return false;
        }

        map = result.Maps.Single();
        grids = result.Grids;
        return true;
    }

    public bool TryLoadMapWithId(MapId mapId, ResPath file, [NotNullWhen(true)] out Entity<MapComponent>? map,
        [NotNullWhen(true)] out HashSet<Entity<MapGridComponent>>? grids,
        DeserializationOptions? options = null, Vector2 offset = default, Angle rot = default)
    {
        map = null;
        grids = null;
        if (_maps.MapExists(mapId))
            throw new InvalidOperationException($"Target map {mapId} already exists");

        var opts = Options(FileCategory.Map, options, offset, rot);
        opts.ForceMapId = mapId;
        if (!TryLoadGeneric(file, out var result, opts) ||
            !_maps.TryGetMap(mapId, out var uid) || !TryComp(uid, out MapComponent? comp))
            return false;

        map = new(uid.Value, comp);
        grids = result.Grids;
        return true;
    }

    public bool TryMergeMap(MapId mapId, ResPath file,
        [NotNullWhen(true)] out HashSet<Entity<MapGridComponent>>? grids,
        DeserializationOptions? options = null, Vector2 offset = default, Angle rot = default)
    {
        grids = null;
        if (!_maps.MapExists(mapId))
            throw new InvalidOperationException($"Target map {mapId} does not exist");

        var opts = Options(FileCategory.Map, options, offset, rot);
        opts.MergeMap = mapId;
        if (!TryLoadGeneric(file, out var result, opts) || !_maps.MapExists(mapId))
            return false;

        grids = result.Grids;
        return true;
    }

    private static string? Value(MappingDataNode node, string key) =>
        node.TryGet<ValueDataNode>(key, out var value) ? value.Value : null;

    // Match only the affected fields. Unrelated upstream edits must survive.
    public static List<string> Apply(MappingDataNode map, SequenceDataNode overrides)
    {
        var pending = overrides.Cast<MappingDataNode>().ToDictionary(row => row.Get<ValueDataNode>("uid").Value);
        var groups = map.Get<SequenceDataNode>("entities");
        var moves = new List<(string Prototype, MappingDataNode Entity)>();
        var removed = 0;
        foreach (var group in groups.Cast<MappingDataNode>())
        {
            var entities = group.Get<SequenceDataNode>("entities");
            var proto = Value(group, "proto");
            for (var i = entities.Count - 1; i >= 0; i--)
            {
                var entity = (MappingDataNode) entities[i];
                var uid = Value(entity, "uid");
                if (uid == null || !pending.TryGetValue(uid, out var row) || proto != Value(row, "proto") ||
                    !entity.TryGet<SequenceDataNode>("components", out var components))
                    continue;

                var byType = components.Cast<MappingDataNode>().ToDictionary(c => c.Get<ValueDataNode>("type").Value);
                if (!byType.TryGetValue("Transform", out var transform) ||
                    Value(transform, "parent") != Value(row, "parent") || Value(transform, "pos") != Value(row, "pos"))
                    continue;

                if (Value(row, "duplicateOf") is { } original)
                {
                    // Delete only a still-identical duplicate in the same prototype group.
                    if (uid == original || entity.Count != 2 || !entities.Cast<MappingDataNode>().Any(other =>
                            Value(other, "uid") == original && other.Count == 2 &&
                            other.TryGet("components", out var twin) && components.Equals(twin)))
                        continue;
                    entities.RemoveAt(i);
                    removed++;
                }
                else
                {
                    if (!ApplyFields(row, components, byType))
                        continue;
                    if (Value(row, "replaceProto") is { } replacement)
                    {
                        entities.RemoveAt(i);
                        moves.Add((replacement, entity));
                    }
                }

                pending.Remove(uid);
            }
        }

        foreach (var (prototype, entity) in moves)
        {
            var group = groups.Cast<MappingDataNode>().FirstOrDefault(g => Value(g, "proto") == prototype);
            if (group == null)
            {
                group = new MappingDataNode { { "proto", new ValueDataNode(prototype) }, { "entities", new SequenceDataNode() } };
                groups.Add(group);
            }
            group.Get<SequenceDataNode>("entities").Add(entity);
        }

        if (moves.Count > 0 || removed > 0)
        {
            for (var i = groups.Count - 1; i >= 0; i--)
            {
                if (((MappingDataNode) groups[i]).Get<SequenceDataNode>("entities").Count == 0)
                    groups.RemoveAt(i);
            }
        }

        if (removed > 0)
        {
            var meta = map.Get<MappingDataNode>("meta");
            var count = int.Parse(meta.Get<ValueDataNode>("entityCount").Value);
            meta["entityCount"] = new ValueDataNode((count - removed).ToString());
        }

        return pending.Keys.ToList();
    }

    private static bool ApplyFields(MappingDataNode row, SequenceDataNode components,
        Dictionary<string, MappingDataNode> byType)
    {
        row.TryGet<MappingDataNode>("before", out var before);
        row.TryGet<MappingDataNode>("after", out var after);
        // Validate the entire row before mutating anything, including absence of newly added fields.
        foreach (var key in (before?.Keys ?? Array.Empty<string>()).Union(after?.Keys ?? Array.Empty<string>()))
        {
            var (type, field) = Split(key);
            var expected = before?.GetValueOrDefault(key);
            var actual = byType.GetValueOrDefault(type)?.GetValueOrDefault(field);
            if (!Equals(expected, actual))
                return false;
        }

        if (before != null)
        {
            foreach (var (key, _) in before)
            {
                var (type, field) = Split(key);
                byType[type].Remove(field);
            }
        }

        if (after != null)
        {
            foreach (var (key, value) in after)
            {
                var (type, field) = Split(key);
                if (!byType.TryGetValue(type, out var component))
                {
                    component = new MappingDataNode { { "type", new ValueDataNode(type) } };
                    byType.Add(type, component);
                    components.Add(component);
                }
                component[field] = value;
            }
        }

        if (before != null)
        {
            foreach (var (key, _) in before)
            {
                var component = byType[Split(key).Type];
                if (component.Count == 1)
                    components.Remove(component);
            }
        }
        return true;
    }

    private static (string Type, string Field) Split(string key)
    {
        var dot = key.IndexOf('.');
        return (key[..dot], key[(dot + 1)..]);
    }
}
