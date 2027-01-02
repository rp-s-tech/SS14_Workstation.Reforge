#nullable enable
using Content.Server.Workstation.Surgery;
using Content.Shared.Damage;
using Content.Shared.Projectiles;
using Content.Shared.Workstation.Surgery;
using Robust.Shared.GameObjects;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;

namespace Content.IntegrationTests.Tests.Workstation;

public sealed class SurgeryExtractionTest : SurgeryTestBase
{
    [Test]
    public async Task ExtractOneObjectPerOperation()
    {
        await PreparePatient();
        var patient = STarget!.Value;
        var surgery = SEntMan.System<SurgerySystem>();

        uint Operate(EntityUid tool, SurgeryStep expected)
        {
            Assert.That(surgery.CanOperate(SPlayer, patient, tool, out var step, out var revision), Is.True);
            Assert.That(step, Is.EqualTo(expected));
            Assert.That(surgery.TryOperate(SPlayer, patient, tool, step, revision), Is.True);
            return revision;
        }

        var first = ToServer(await Spawn("SurvivalKnife"));
        var second = ToServer(await Spawn("SurvivalKnife"));
        await Server.WaitPost(() =>
        {
            foreach (var knife in new[] { first, second })
            {
                var hit = new ProjectileHitEvent(new DamageSpecifier(), patient);
                SEntMan.EventBus.RaiseLocalEvent(knife, ref hit);
                Assert.That(SComp<EmbeddableProjectileComponent>(knife).EmbeddedIntoUid, Is.EqualTo(patient));
            }
        });

        var scalpel = ToServer(await PlaceInHands("Scalpel"));
        await Server.WaitPost(() => { Operate(scalpel, SurgeryStep.Incise); });
        var retractor = ToServer(await PlaceInHands("Retractor"));
        await Server.WaitPost(() => { Operate(retractor, SurgeryStep.Retract); });

        var hemostat = ToServer(await PlaceInHands("Hemostat"));
        await Server.WaitPost(() =>
        {
            var embedded = SComp<EmbeddedContainerComponent>(patient).EmbeddedObjects;
            Assert.That(embedded, Has.Count.EqualTo(2));
            var revision = Operate(hemostat, SurgeryStep.Extract);
            Assert.That(embedded, Has.Count.EqualTo(1));
            Assert.That(surgery.TryOperate(SPlayer, patient, hemostat, SurgeryStep.Extract, revision), Is.False);
            Assert.That(embedded, Has.Count.EqualTo(1));

            Operate(hemostat, SurgeryStep.Extract);
            Assert.That(embedded, Is.Empty);
            Assert.That(surgery.CanOperate(SPlayer, patient, hemostat, out _, out _), Is.False);
        });

        await RunTicks(2);
        Assert.That(SEntMan.HasComponent<EmbeddedContainerComponent>(patient), Is.False);
        foreach (var knife in new[] { first, second })
        {
            Assert.That(SComp<EmbeddableProjectileComponent>(knife).EmbeddedIntoUid, Is.Null);
            Assert.That(SComp<TransformComponent>(knife).ParentUid, Is.Not.EqualTo(patient));
            Assert.That(SComp<PhysicsComponent>(knife).BodyType, Is.EqualTo(BodyType.Dynamic));
        }
    }
}
