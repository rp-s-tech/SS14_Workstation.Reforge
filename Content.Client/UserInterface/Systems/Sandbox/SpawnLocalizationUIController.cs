using System.Numerics;
using Robust.Client.Placement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Localization;
using Robust.Shared.Timing;

namespace Content.Client.UserInterface.Systems.Sandbox;

/// <summary>Localize the engine's spawn windows without replacing their placement logic.</summary>
public sealed partial class SpawnLocalizationUIController : UIController
{
    [Dependency] private IPlacementManager _placement = default!;
    [Dependency] private ILocalizationManager _loc = default!;

    private EntitySpawnWindow? _entities;
    private TileSpawnWindow? _tiles;
    private string? _direction;
    private string? _translated;

    public override void Initialize()
    {
        UIManager.WindowRoot.OnChildAdded += Opened;
        UIManager.WindowRoot.OnChildRemoved += Closed;
    }

    private void Opened(Control child)
    {
        if (child is TileSpawnWindow tiles)
            _tiles = tiles;

        if (child is not EntitySpawnWindow window)
            return;

        _entities = window;
        window.MinSize = new Vector2(540, 200);
        // Layout has not run on the first opening. Preserve the XAML height and user resizing.
        if (window.SetWidth < 540)
            window.SetWidth = 680;
        var menu = window.OverrideMenu;
        var modes = _placement.AllModeNames;
        for (var i = 0; i < menu.ItemCount; i++)
        {
            var id = menu.GetItemId(i);
            if (id >= 0 && id < modes.Length && _loc.TryGetString($"placement-mode-{modes[id]}", out var text))
                menu.SetItemText(i, text);
        }

        window.PrototypeList.OnChildAdded += UpdateTooltip;
        foreach (var button in window.PrototypeList.Children)
            UpdateTooltip(button);
    }

    private static void UpdateTooltip(Control child)
    {
        if (child is not EntitySpawnButton button || button.EntityLabel.Text is not { } name ||
            button.ActualButton.ToolTip is not { } tooltip || !tooltip.StartsWith(button.PrototypeID + "\n", StringComparison.Ordinal))
            return;

        if (name != button.PrototypeID)
            button.ActualButton.ToolTip = $"{name}\n{tooltip}";
    }

    private void Closed(Control child)
    {
        if (child == _entities)
        {
            _entities.PrototypeList.OnChildAdded -= UpdateTooltip;
            _entities = null;
        }
        if (child == _tiles)
            _tiles = null;
    }

    public override void FrameUpdate(FrameEventArgs args)
    {
        // The engine rewrites these labels after opening and on rotation.
        if (_entities == null && _tiles == null)
            return;

        var direction = _placement.Direction.ToString();
        if (_direction != direction)
        {
            _direction = direction;
            _translated = _loc.TryGetString($"zzzz-fmt-direction-{direction}", out var text) ? text : direction;
        }

        if (_entities != null && _entities.RotationLabel.Text != _translated)
            _entities.RotationLabel.Text = _translated;
        if (_tiles != null && _tiles.RotationLabel.Text != _translated)
            _tiles.RotationLabel.Text = _translated;
    }
}
