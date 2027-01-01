using Content.Shared.Maps;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.Server.Workstation.StationGoals;

/// <summary>One station's order. Runtime progress never belongs to the shared prototype.</summary>
[Prototype]
public sealed partial class StationGoalPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Announcement;

    [DataField(required: true)]
    public List<LocId> Pages = [];

    [DataField]
    public bool Automatic = true;

    [DataField]
    public int MinPlayers = 1;

    [DataField]
    public int MaxPlayers = int.MaxValue;

    [DataField]
    public List<ProtoId<GameMapPrototype>> Maps = [];

    [DataField]
    public List<ProtoId<GameMapPrototype>> ExcludedMaps = [];

    public bool CanSelect(string? mapId, int players)
    {
        return Automatic && Pages.Count > 0 && players >= MinPlayers && players <= MaxPlayers
            && (Maps.Count == 0 || mapId != null && Maps.Contains(mapId))
            && (mapId == null || !ExcludedMaps.Contains(mapId));
    }
}
