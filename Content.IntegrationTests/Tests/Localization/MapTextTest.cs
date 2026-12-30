using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server.Maps;
using Content.Shared.Warps;
using Robust.Shared.Console;
using Robust.Shared.EntitySerialization;
using Robust.Shared.Map;
using Robust.Shared.GameObjects;
using Robust.Shared.Utility;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Localization;

public sealed class MapTextTest : GameTest
{
    [TestCase("loadmap", "/Maps/Dungeon/RandomMap/bagelrandom.yml", "", 7201)]
    [TestCase("loadgrid", "Maps/Lavaland/shinobi_graveyard.yml", " 3 4 90 true", 7202)]
    public async Task OriginalConsoleCommandsApplyOverrides(string command, string path, string suffix, int id)
    {
        await Server.WaitAssertion(() =>
        {
            var entities = Server.ResolveDependency<IEntityManager>();
            var maps = entities.System<SharedMapSystem>();
            var mapId = new MapId(id);
            if (command == "loadgrid")
                maps.CreateMap(mapId, false);

            try
            {
                Server.ResolveDependency<IConsoleHost>().ExecuteCommand($"{command} {id} \"{path}\"{suffix}");
                Assert.That(maps.MapExists(mapId), Is.True);
                Server.ResolveDependency<IConsoleHost>().ExecuteCommand($"mapinit {id}");
                Assert.That(maps.IsInitialized(mapId), Is.True);
                var query = entities.AllEntityQueryEnumerator<LocalizedMapEntityComponent, TransformComponent>();
                while (query.MoveNext(out var uid, out var label, out var transform))
                {
                    if (transform.MapID != mapId)
                        continue;

                    if (command == "loadmap")
                        Assert.That(label.DescriptionId, Is.EqualTo("ws-maps-desc-signspace-would-it-even-be-space-station"));
                    else
                        Assert.That(label.NameId, Is.EqualTo("ws-maps-name-grave"));
                    var meta = entities.GetComponent<MetaDataComponent>(uid);
                    var loc = Server.ResolveDependency<ILocalizationManager>();
                    if (command == "loadmap")
                        Assert.That(meta.EntityDescription, Is.EqualTo(loc.GetString("ws-maps-desc-signspace-would-it-even-be-space-station")));
                    else
                        Assert.That(meta.EntityName, Is.EqualTo(loc.GetString("ws-maps-name-grave")));
                    return;
                }
                Assert.Fail($"No overridden entity loaded by {command}");
            }
            finally
            {
                if (maps.MapExists(mapId))
                    maps.DeleteMap(mapId);
            }
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GameAndEditorLoadDifferentViewsOfTheSameFile(bool editor)
    {
        await Server.WaitAssertion(() =>
        {
            var entities = Server.ResolveDependency<IEntityManager>();
            var loader = entities.System<MapOverrideSystem>();
            var path = new ResPath("/Maps/Lavaland/shinobi_graveyard.yml");
            var maps = entities.System<SharedMapSystem>();
            maps.CreateMap(out var mapId);
            var options = new MapLoadOptions
            {
                DeserializationOptions = DeserializationOptions.Default with { StoreYamlUids = editor },
                ExpectedCategory = FileCategory.Grid,
                MergeMap = mapId,
            };
            try
            {
                Assert.That(loader.TryLoadGeneric(path, out var result, options), Is.True);
                // The engine migrates the original hydroponicsSoil ID after applying overrides.
                var grave = result!.Entities.Single(uid =>
                    entities.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "HydroponicsSoil");
                if (editor)
                {
                    Assert.That(entities.HasComponent<LocalizedMapEntityComponent>(grave), Is.False);
                    Assert.That(entities.GetComponent<MetaDataComponent>(grave).EntityName, Is.EqualTo("grave"));
                }
                else
                {
                    Assert.That(entities.GetComponent<LocalizedMapEntityComponent>(grave).NameId,
                        Is.EqualTo("ws-maps-name-grave"));
                }
            }
            finally
            {
                maps.DeleteMap(mapId);
            }
        });
    }

    [Test]
    public async Task MapLabelsRespectOverrides()
    {
        await Server.WaitAssertion(() =>
        {
            var entities = Server.ResolveDependency<IEntityManager>();
            var loc = Server.ResolveDependency<ILocalizationManager>();
            const string label = "ws-maps-beacon-port-bow";
            var entity = entities.CreateEntityUninitialized("Crowbar");
            try
            {
                entities.AddComponent<LocalizedMapEntityComponent>(entity).NameId = label;
                var warp = entities.AddComponent<WarpPointComponent>(entity);
                warp.Location = label;
                entities.InitializeAndStartEntity(entity, doMapInit: true);
                Assert.That(entities.GetComponent<MetaDataComponent>(entity).EntityName, Is.EqualTo("Нос, левый борт"));
                Assert.That(warp.GetDisplayName(loc), Is.EqualTo("Нос, левый борт"));
                warp.CustomLabel = true;
                Assert.That(warp.GetDisplayName(loc), Is.EqualTo(label));
            }
            finally
            {
                entities.DeleteEntity(entity);
            }
        });
    }
}
