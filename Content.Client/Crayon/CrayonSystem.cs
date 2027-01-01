using Content.Client.Items;
using Content.Client.Stylesheets;
using Content.Shared.Crayon;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client.Crayon;

public sealed partial class CrayonSystem : SharedCrayonSystem
{
    // Keep prototype IDs on the wire and in drawing queues. Single letters are actual glyphs.
    internal static string DrawingName(string state) =>
        state.Length > 1 && Robust.Shared.Localization.Loc.TryGetString("ws-crayon-shape-" + state, out var name)
            ? name
            : state;

    public override void Initialize()
    {
        base.Initialize();

        Subs.ItemStatus<CrayonComponent>(ent => new StatusControl(ent));
    }

    private sealed class StatusControl : Control
    {
        private readonly Entity<CrayonComponent> _crayon;
        private readonly Label _label;
        private string? _lastState;

        public StatusControl(Entity<CrayonComponent> crayon)
        {
            _crayon = crayon;
            // LimitedCharges already supplies the count above this line.
            _label = new Label { ClipText = true, StyleClasses = { StyleClass.ItemStatus } };
            AddChild(_label);
        }

        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);

            _label.FontColorOverride = _crayon.Comp.Color;
            if (_lastState != _crayon.Comp.SelectedState)
            {
                _lastState = _crayon.Comp.SelectedState;
                _label.Text = DrawingName(_lastState);
            }
        }
    }
}
