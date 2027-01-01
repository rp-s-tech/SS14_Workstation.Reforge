#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.Server.Doors.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Power;
using Robust.Server.GameObjects;

namespace Content.IntegrationTests.Tests.Doors;

[TestOf(typeof(FirelockSystem))]
public sealed class FirelockLightTest : GameTest
{
    [Test]
    public async Task WarningLightClearsOnPowerLossAndOpening()
    {
        await Server.WaitAssertion(() =>
        {
            var doors = Server.System<DoorSystem>();
            var lights = Server.System<PointLightSystem>();
            foreach (var prototype in new[] { "Firelock", "FirelockGlass", "FirelockEdge" })
            {
                var uid = SSpawn(prototype);
                var light = SComp<PointLightComponent>(uid);
                doors.SetState(uid, DoorState.Closed);

                // Reproduce a lit warning between two atmospheric checks.
                lights.SetEnabled(uid, true, light);
                var powerOff = new PowerChangedEvent(false, 0);
                SEntMan.EventBus.RaiseLocalEvent(uid, ref powerOff);
                Assert.That(light.Enabled, Is.False, prototype);

                var powerOn = new PowerChangedEvent(true, 100);
                SEntMan.EventBus.RaiseLocalEvent(uid, ref powerOn);
                lights.SetEnabled(uid, true, light);
                Assert.That(light.Enabled, Is.True, prototype);
                doors.SetState(uid, DoorState.Opening);
                Assert.That(light.Enabled, Is.False, prototype);
            }
        });
    }
}
