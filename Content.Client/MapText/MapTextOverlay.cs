using System.Numerics;
using Content.Shared.MapText;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.RichText;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.MapText;

/// <summary>
/// Draws map text as an overlay
/// </summary>
public sealed class MapTextOverlay : Overlay
{
    private readonly List<UIBox2> _labels = new();
    private readonly IConfigurationManager _configManager;
    private readonly IEntityManager _entManager;
    private readonly IUserInterfaceManager _uiManager;
    private readonly SharedTransformSystem _transform;
    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public MapTextOverlay(
        IConfigurationManager configManager,
        IEntityManager entManager,
        IUserInterfaceManager uiManager,
        SharedTransformSystem transform,
        IResourceCache resourceCache,
        IPrototypeManager prototypeManager)
    {
        _configManager = configManager;
        _entManager = entManager;
        _uiManager = uiManager;
        _transform = transform;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.ViewportControl == null)
            return;

        var scale = _configManager.GetCVar(CVars.DisplayUIScale);

        if (scale == 0f)
            scale = _uiManager.DefaultUIScale;

        DrawWorld(args.ScreenHandle, args, scale);
    }

    private bool Overlaps(UIBox2 box)
    {
        foreach (var other in _labels)
        {
            if (other.Intersects(box))
                return true;
        }

        return false;
    }

    private void DrawWorld(DrawingHandleScreen handle, OverlayDrawArgs args, float scale)
    {
        if (args.ViewportControl is not Control viewport)
            return;

        _labels.Clear();
        var area = viewport.GlobalPixelRect;
        var matrix = args.ViewportControl.GetWorldToScreenMatrix();
        var query = _entManager.AllEntityQueryEnumerator<MapTextComponent>();

        // Enlarge bounds to try prevent pop-in due to large text.
        var bounds = args.WorldBounds.Enlarged(2);

        while(query.MoveNext(out var uid, out var mapText))
        {
            var mapPos = _transform.GetMapCoordinates(uid);

            if (mapPos.MapId != args.MapId)
                continue;

            if (!bounds.Contains(mapPos.Position))
                continue;

            if (mapText.CachedFont == null)
                continue;

            var pos = Vector2.Transform(mapPos.Position, matrix) + mapText.Offset;
            var dimensions = handle.GetDimensions(mapText.CachedFont, mapText.CachedText, scale);
            // In a camera feed several world labels can project onto the same pixels.
            // Keep each caption inside this viewport, including its outline.
            var min = (Vector2) area.TopLeft + new Vector2(2);
            var max = Vector2.Max(min, (Vector2) area.BottomRight - dimensions - new Vector2(2));
            var anchor = (pos - dimensions / 2f).Rounded();
            if (anchor.X > area.Right || anchor.Y > area.Bottom ||
                anchor.X + dimensions.X < area.Left || anchor.Y + dimensions.Y < area.Top)
                continue;

            var drawPosition = Vector2.Clamp(anchor, min, max);
            var step = dimensions.Y + 3;
            var best = drawPosition;
            for (var i = 0; i <= 2 * _labels.Count; i++)
            {
                var shift = (i + 1) / 2 * step;
                var y = drawPosition.Y + (i % 2 == 0 ? shift : -shift);
                if (y < min.Y || y > max.Y)
                    continue;

                var box = UIBox2.FromDimensions(new Vector2(drawPosition.X, y), dimensions);
                if (Overlaps(box))
                    continue;

                best = box.TopLeft;
                break;
            }

            drawPosition = best;
            _labels.Add(UIBox2.FromDimensions(drawPosition, dimensions));
            handle.DrawString(mapText.CachedFont, drawPosition, mapText.CachedText, scale, mapText.Color, TextOutline.Default);
        }
    }
}
