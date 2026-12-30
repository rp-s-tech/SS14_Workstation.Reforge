#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server.Fax;
using Content.Shared.Fax.Components;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests.Localization;

public sealed class FaxLocalizationTest : GameTest
{
    [TestCase("FaxMachineBase", "ws-fax-unknown")]
    [TestCase("FaxMachineCentcom", "ws-fax-centcom")]
    [TestCase("FaxMachineCaptain", "ws-fax-captain")]
    public async Task DefaultNameIsNotSerialized(string prototype, string key)
    {
        await Server.WaitAssertion(() =>
        {
            var fax = SComp<FaxMachineComponent>(SSpawn(prototype));
            var loc = Server.ResolveDependency<ILocalizationManager>();
            var system = Server.System<FaxSystem>();
            Assert.That(loc.HasString(key), Is.True);
            Assert.That(system.GetFaxName(fax), Is.EqualTo(loc.GetString(key)));
            Assert.That(fax.FaxName, Is.Empty);

            fax.FaxName = "Архив № 2";
            Assert.That(system.GetFaxName(fax), Is.EqualTo("Архив № 2"));
            fax.FaxName = string.Empty;
            Assert.That(system.GetFaxName(fax), Is.EqualTo(loc.GetString(key)));
            Assert.That(fax.FaxName, Is.Empty);
        });
    }

    [Test]
    public async Task ExplicitPrototypeNameIsPreserved()
    {
        await Server.WaitAssertion(() =>
        {
            var fax = SComp<FaxMachineComponent>(SSpawn("FaxMachineSyndie"));
            var system = Server.System<FaxSystem>();
            Assert.That(system.GetFaxName(fax), Is.EqualTo("ERR*?*%!"));
        });
    }
}
