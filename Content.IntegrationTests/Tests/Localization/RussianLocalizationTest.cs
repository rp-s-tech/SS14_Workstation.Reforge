#nullable enable
using System.Globalization;
using Content.IntegrationTests.Fixtures;
using Content.Server.Maps;
using Content.Shared.Maps;
using Robust.Shared.Prototypes;
using Robust.Shared.ContentPack;
using Robust.Shared.Localization;
using Robust.Shared.Utility;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests.Localization;

public sealed class RussianLocalizationTest : GameTest, IDisposable
{
    private const string FallbackId = "integration-test-english-only";
    private readonly MemoryContentRoot _resources = new();

    // Both instances mount a test-only resource and change their fallback list.
    public override PoolSettings PoolSettings => new() { Connected = true, Fresh = true, Destructive = true };

    [Test]
    public async Task RussianDefaultAndEnglishFallback()
    {
        _resources.AddOrUpdateFile(new ResPath("en-US/integration-test.ftl"), """
            integration-test-english-only = English: { NATURALFIXED($value, 2) }
            integration-test-english-many = { MANY("second", $count) }
            """);
        _resources.AddOrUpdateFile(new ResPath("ru-RU/integration-test.ftl"), """
            integration-test-ru-plural = { RU-PLURAL($count, "секунда", "секунды", "секунд") }
            integration-test-ru-fraction = { RU-PLURAL($count, "целая", "целые", "целых", "дробь") }
            integration-test-ru-accusative = { MANY("секунду", $count) }
            integration-test-ru-nominative = { MANY("секунд", $count) }
            integration-test-ru-makeplural = { MAKEPLURAL($word) }
            integration-test-ru-many = { MANY($word, $count) }
            """);

        await Server.WaitAssertion(() =>
        {
            CheckLocale(Server);
            var map = Server.ResolveDependency<IPrototypeManager>().Index<GameMapPrototype>("Bagel");
            var original = map.MapName;
            Assert.That(Server.ResolveDependency<IGameMapManager>().GetMapDisplayName(map),
                Is.EqualTo("Bagel Station"));
            Assert.That(map.MapName, Is.EqualTo(original));
        });
        await Client.WaitAssertion(() => CheckLocale(Client));
    }

    private void CheckLocale(RobustIntegrationTest.IntegrationInstance instance)
    {
        var loc = instance.ResolveDependency<ILocalizationManager>();
        Assert.That(loc.DefaultCulture?.Name, Is.EqualTo("ru-RU"));
        Assert.That(loc.HasCulture(CultureInfo.GetCultureInfo("en-US")), Is.True);
        Assert.That(loc.GetString("generic-and"), Is.EqualTo("и"));

        Assert.That(loc.GetString("anomaly-generator-charges", ("charges", 22)), Is.EqualTo("22 заряда"));
        Assert.That(loc.GetString("alert-level-blue-announcement"), Does.Contain(loc.GetString("alert-level-blue-instructions")));
        var material = loc.GetString("lathe-menu-material-amount", ("amount", 12.5), ("unit", "лист"));
        Assert.That(material, Does.Contain("12,5").And.Contain("лист"));
        Assert.That(loc.GetString("genpop-locker-action-reset-sentence", ("percent", 100)), Does.Contain("100%"));

        // A temporary English-only message keeps this test valid even with full Russian coverage.
        Assert.That(loc.HasString(FallbackId), Is.False);
        instance.ResolveDependency<IResourceManager>().AddRoot(new ResPath("/Locale"), _resources);
        loc.ReloadLocalizations();
        Assert.That(loc.GetString(FallbackId, ("value", 12.5)), Is.EqualTo("English: 12.5"));
        Assert.That(loc.GetString("generic-and"), Is.EqualTo("и"));
        CheckGrammar(loc);

        loc.SetFallbackCulture();
        Assert.That(loc.TryGetString(FallbackId, out _, ("value", 12.5)), Is.False);
    }

    private static void CheckGrammar(ILocalizationManager loc)
    {
        // The last two digits override the final digit for 11–14, including in larger numbers.
        (double Count, string Form)[] cases =
        [
            (0, "секунд"), (1, "секунда"), (2, "секунды"), (4, "секунды"), (5, "секунд"),
            (11, "секунд"), (12, "секунд"), (13, "секунд"), (14, "секунд"),
            (21, "секунда"), (22, "секунды"), (101, "секунда"), (111, "секунд"), (112, "секунд"),
            (-21, "секунда"), (-22, "секунды"), (-11, "секунд"), (1.5, "секунды"),
        ];

        using (Assert.EnterMultipleScope())
        {
            foreach (var (count, form) in cases)
            {
                var result = loc.GetString("integration-test-ru-plural", ("count", count));
                Assert.That(result, Is.EqualTo(form), $"RU-PLURAL({count})");
            }

            Assert.That(loc.GetString("integration-test-ru-fraction", ("count", 1.5)), Is.EqualTo("дробь"));
            Assert.That(loc.GetString("integration-test-ru-fraction", ("count", "1,5")), Is.EqualTo("дробь"));
            Assert.That(loc.GetString("integration-test-ru-fraction", ("count", "1.5")), Is.EqualTo("дробь"));
            Assert.That(loc.GetString("integration-test-ru-fraction", ("count", 2)), Is.EqualTo("целые"));
            Assert.That(loc.GetString("integration-test-ru-accusative", ("count", 21)), Is.EqualTo("секунду"));
            Assert.That(loc.GetString("integration-test-ru-accusative", ("count", 22)), Is.EqualTo("секунды"));
            Assert.That(loc.GetString("integration-test-ru-accusative", ("count", 11)), Is.EqualTo("секунд"));
            Assert.That(loc.GetString("integration-test-ru-nominative", ("count", 1)), Is.EqualTo("секунда"));
            Assert.That(loc.GetString("integration-test-ru-nominative", ("count", 2)), Is.EqualTo("секунды"));
            Assert.That(loc.GetString("integration-test-ru-nominative", ("count", 5)), Is.EqualTo("секунд"));
            // A standalone plural differs from both counted forms for this noun.
            Assert.That(loc.GetString("integration-test-ru-makeplural", ("word", "предмет")), Is.EqualTo("предметы"));
            Assert.That(loc.GetString("integration-test-ru-many", ("word", "предмет"), ("count", 2)),
                Is.EqualTo("предмета"));
            Assert.That(loc.GetString("integration-test-ru-many", ("word", "предмет"), ("count", 5)),
                Is.EqualTo("предметов"));
            Assert.That(loc.GetString("integration-test-ru-makeplural", ("word", "квантотакт")),
                Is.EqualTo("квантотакт"));
            Assert.That(loc.GetString("integration-test-ru-many", ("word", "квантотакт"), ("count", 2)),
                Is.EqualTo("квантотакт"));

            // A fallback message must still use the English formatter in the owning bundle.
            Assert.That(loc.GetString("integration-test-english-many", ("count", 1)), Is.EqualTo("second"));
            Assert.That(loc.GetString("integration-test-english-many", ("count", 2)), Is.EqualTo("seconds"));
        }
    }

    public void Dispose() => _resources.Dispose();
}
