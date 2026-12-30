using System.IO;
using System.Linq;
using Content.Server.Maps;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;

namespace Content.IntegrationTests.Tests.Localization;

public sealed class MapOverrideTest
{
    private static MappingDataNode Map(string name) =>
        (MappingDataNode) DataNodeParser.ParseYamlStream(new StringReader($$"""
            entities:
            - proto: Example
              entities:
              - uid: 12
                components:
                - type: Transform
                  parent: 2
                  pos: 1,3
                - type: MetaData
                  name: {{name}}
                  desc: keep
            """)).Single().Root;

    private static SequenceDataNode Changes(string pos) =>
        (SequenceDataNode) DataNodeParser.ParseYamlStream(new StringReader($$"""
            - uid: 12
              proto: Example
              parent: 2
              pos: {{pos}}
              before: {MetaData.name: Old}
              after: {MetaData.name: New}
              replaceProto: Replacement
            """)).Single().Root;

    [TestCase("Upstream", "1,3")]
    [TestCase("Old", "2,3")]
    public void StaleRowLeavesEntireEntityIntact(string name, string position)
    {
        var map = Map(name);
        Assert.That(MapOverrideSystem.Apply(map, Changes(position)), Is.EquivalentTo(new[] { "12" }));
        Assert.That(map, Is.EqualTo(Map(name)));
    }

    [Test]
    public void ReplacementPreservesUnrelatedFields()
    {
        var map = Map("Old");
        Assert.That(MapOverrideSystem.Apply(map, Changes("1,3")), Is.Empty);
        var expected = Map("New");
        var group = (MappingDataNode) expected.Get<SequenceDataNode>("entities")[0];
        group["proto"] = new Robust.Shared.Serialization.Markdown.Value.ValueDataNode("Replacement");
        // NUnit compares enumerables in order. YAML mapping keys are unordered.
        Assert.That(map.Equals(expected), Is.True);
    }
}
