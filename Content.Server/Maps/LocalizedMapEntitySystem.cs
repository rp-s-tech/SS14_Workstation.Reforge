namespace Content.Server.Maps;

public sealed partial class LocalizedMapEntitySystem : EntitySystem
{
    [Dependency] private MetaDataSystem _metaData = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<LocalizedMapEntityComponent> ent, ref MapInitEvent args)
    {
        var metadata = MetaData(ent);
        if (metadata.EntityPrototype is not { } prototype)
            return;

        // A mapper or another system may already have supplied a custom name or description.
        if (ent.Comp.NameId is { } name && metadata.EntityName == prototype.Name)
            _metaData.SetEntityName(ent, Loc.GetString(name), metadata);

        if (ent.Comp.DescriptionId is { } description && metadata.EntityDescription == prototype.Description)
            _metaData.SetEntityDescription(ent, Loc.GetString(description), metadata);
    }
}
