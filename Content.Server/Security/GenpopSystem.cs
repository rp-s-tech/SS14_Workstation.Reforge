using Content.Shared.Security.Components;
using Content.Shared.Security.Systems;
using Content.Shared.Wall;
using Robust.Shared.Map;

namespace Content.Server.Security;

public sealed partial class GenpopSystem : SharedGenpopSystem
{
    private const float GenpopIDEjectDistanceFromWall = 1f;

    private EntityCoordinates GetEjectCoordinates(EntityUid uid)
    {
        var xform = Transform(uid);
        var spawnCoordinates = xform.Coordinates;
        // Eject both cards and printed copies outside the wall.
        if (TryComp<WallMountComponent>(uid, out var wallMountComponent))
        {
            var offset = (wallMountComponent.Direction + xform.LocalRotation - Math.PI / 2).ToVec() * GenpopIDEjectDistanceFromWall;
            spawnCoordinates = spawnCoordinates.Offset(offset);
        }
        return spawnCoordinates;
    }

    protected override void CreateId(Entity<GenpopLockerComponent> ent, EntityUid actor, GenpopLockerIdConfiguredMessage args)
    {
        var name = args.Name;
        var sentence = args.Sentence;
        var crime = args.Crime;
        var uid = Spawn(ent.Comp.IdCardProto, GetEjectCoordinates(ent.Owner));
        ent.Comp.LinkedId = uid;
        IdCard.TryChangeFullName(uid, name);

        if (TryComp<GenpopIdCardComponent>(uid, out var id))
        {
            id.Crime = crime;
            id.SentenceDuration = TimeSpan.FromMinutes(sentence);
            Dirty(uid, id);
        }
        if (sentence > 0)
            IdCard.SetExpireTime(uid, TimeSpan.FromMinutes(sentence) + Timing.CurTime);

        if (args.Record is { } record)
            RegisterSentence(ent.Owner, uid, actor, args, new(record.Id, GetEntity(record.Station)));

        var metaData = MetaData(ent);
        MetaDataSystem.SetEntityName(ent, Loc.GetString("genpop-locker-name-used", ("name", name)), metaData);
        MetaDataSystem.SetEntityDescription(ent, Loc.GetString("genpop-locker-desc-used", ("name", name)), metaData);
        Dirty(ent);
    }
}
