using Content.Shared.Projectiles;

namespace Content.Server.Workstation.Surgery;

public sealed partial class SurgerySystem
{
    [Dependency] private SharedProjectileSystem _projectiles = default!;

    private Entity<EmbeddableProjectileComponent>? FindExtractable(EntityUid patient)
    {
        if (!TryComp<EmbeddedContainerComponent>(patient, out var container))
            return null;

        foreach (var uid in container.EmbeddedObjects)
        {
            if (!TerminatingOrDeleted(uid) &&
                TryComp<EmbeddableProjectileComponent>(uid, out var projectile) &&
                projectile.EmbeddedIntoUid == patient &&
                projectile.RemovalTime != null)
                return (uid, projectile);
        }

        return null;
    }

    private bool CanExtract(EntityUid patient) => FindExtractable(patient) != null;

    private bool TryExtract(EntityUid patient)
    {
        if (FindExtractable(patient) is not { } item)
            return false;

        // Detach one object per operation. The projectile system handles physics and DeleteOnRemove.
        _projectiles.EmbedDetach(item.Owner, item.Comp);
        return item.Comp.DeleteOnRemove || item.Comp.EmbeddedIntoUid == null;
    }
}
