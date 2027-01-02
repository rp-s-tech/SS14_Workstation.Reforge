using System.Linq;
using Content.Shared.Body;
using Content.Shared.Humanoid;
using Robust.Shared.Containers;

namespace Content.Server.Workstation.Surgery;

/// <summary>Category IDs for the current body. CanOperate covers anatomy only, including for corpses.</summary>
public sealed record OrganAssessment(
    bool Supported,
    bool CanOperate,
    string Species,
    IReadOnlyList<string> Present,
    IReadOnlyList<string> Missing);

public sealed partial class OrganAssessmentSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _containers = default!;

    /// <summary>
    /// Recompute on demand so organ removal, resuscitation and cloning never reuse a previous diagnosis.
    /// The body's own initial layout defines what can be missing, even if its appearance changes.
    /// </summary>
    public OrganAssessment Assess(EntityUid patient)
    {
        var species = CompOrNull<HumanoidProfileComponent>(patient)?.Species.Id ?? string.Empty;
        if (!HasComp<BodyComponent>(patient) ||
            !_containers.TryGetContainer(patient, BodyComponent.ContainerID, out var organs))
            return new(false, false, species, [], []);

        var present = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var uid in organs.ContainedEntities)
        {
            if (TryComp<OrganComponent>(uid, out var organ) && organ.Category is { } category)
                present.Add(category.Id);
        }

        if (!TryComp<InitialBodyComponent>(patient, out var initial))
            return new(false, false, species, present.ToArray(), []);

        var expected = initial.Organs.Keys;
        var missing = expected.Select(key => key.Id)
            .Where(id => !present.Contains(id))
            .Order(StringComparer.Ordinal)
            .ToArray();

        // A slime core occupies the Brain category. Slimes and dionas naturally lack a heart.
        var supported = species.Length > 0 &&
                        expected.Contains("Torso") &&
                        expected.Contains("Head") &&
                        expected.Contains("Brain");
        var canOperate = supported &&
                         !missing.Any(id => id is "Torso" or "Head" or "Brain" or "Heart" or "Lungs");

        return new(supported, canOperate, species, present.ToArray(), missing);
    }
}
