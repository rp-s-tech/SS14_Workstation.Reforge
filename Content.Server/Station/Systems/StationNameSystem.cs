using System.Text;
using System.Text.RegularExpressions;
using Content.Server.Station.Components;
using Content.Shared.Station.Components;

namespace Content.Server.Station.Systems;

/// <summary>
/// This handles naming stations.
/// </summary>
public sealed partial class StationNameSystem : EntitySystem
{
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private ILocalizationManager _loc = default!;

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex TitleSeparator();

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<StationNameSetupComponent, ComponentInit>(OnStationNameSetupInit);
    }

    private void OnStationNameSetupInit(EntityUid uid, StationNameSetupComponent component, ComponentInit args)
    {
        if (!HasComp<StationDataComponent>(uid))
            return;

        _station.RenameStation(uid, GenerateStationName(component), false);
    }

    /// <summary>
    /// Generates a station name from the given config.
    /// </summary>
    private string GenerateStationName(StationNameSetupComponent config)
    {
        // The station initializes before its map is assigned. Keep the generated callsign
        // and translate only the literal title in the station's own template.
        var template = config.StationNameTemplate;
        var name = config.NameGenerator?.FormatName(template) ?? template;
        var title = template.Replace("{0}", "").Replace("{1}", "").Trim();
        if (title.Length == 0 || !Ascii.IsValid(title) || !name.Contains(title, StringComparison.Ordinal))
            return name;

        var key = TitleSeparator().Replace(title, "-").Trim('-').ToLowerInvariant();
        return key.Length > 0 && _loc.TryGetString($"station-map-title-{key}", out var translated)
            ? name.Replace(title, translated, StringComparison.Ordinal)
            : name;
    }
}
