using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Localization;
using Robust.Shared.Serialization.TypeSerializers.Implementations;
using Robust.Shared.Utility;

namespace Content.Client.Localizations;

/// <summary>
/// Resolve translated artwork on the client only. Never change a shared prototype,
/// a networked state or the fallback artwork used by other cultures.
/// </summary>
public static class LocalizedSprite
{
    public static bool IsRussian => IoCManager.Resolve<ILocalizationManager>().DefaultCulture?.TwoLetterISOLanguageName == "ru";

    public static ResPath Texture(ResPath path)
    {
        if (!IsRussian || !path.CanonPath.EndsWith(".png", StringComparison.Ordinal)
            || path.CanonPath.EndsWith("-ru.png", StringComparison.Ordinal))
            return path;

        var variant = new ResPath(path.CanonPath[..^4] + "-ru.png");
        var absolute = variant.IsRooted ? variant : SpriteSpecifierSerializer.TextureRoot / variant;
        return IoCManager.Resolve<IResourceCache>().ContentFileExists(absolute) ? variant : path;
    }

    public static string State(RSI? sheet, string state)
    {
        if (sheet == null || !IsRussian || state.EndsWith("-ru", StringComparison.Ordinal))
            return state;
        var translated = state + "-ru";
        return sheet.TryGetState(translated, out _) ? translated : state;
    }

    public static SpriteSpecifier Localize(this SpriteSystem sprites, SpriteSpecifier specifier)
    {
        if (specifier is SpriteSpecifier.Texture texture)
        {
            var path = Texture(texture.TexturePath);
            return path == texture.TexturePath ? specifier : new SpriteSpecifier.Texture(path);
        }

        if (specifier is not SpriteSpecifier.Rsi rsi || !IsRussian || rsi.RsiState.EndsWith("-ru", StringComparison.Ordinal))
            return specifier;

        var file = rsi.RsiPath.IsRooted ? rsi.RsiPath : SpriteSpecifierSerializer.TextureRoot / rsi.RsiPath;
        var state = rsi.RsiState + "-ru";
        return IoCManager.Resolve<IResourceCache>().TryGetResource<RSIResource>(file, out var resource)
            && resource.RSI.TryGetState(state, out _)
            ? new SpriteSpecifier.Rsi(rsi.RsiPath, state)
            : specifier;
    }
}
