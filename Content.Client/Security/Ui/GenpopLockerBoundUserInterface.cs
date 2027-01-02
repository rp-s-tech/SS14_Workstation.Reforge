using Content.Shared.Security.Components;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client.Security.Ui;

[UsedImplicitly]
public sealed class GenpopLockerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private GenpopLockerMenu? _menu;
    private GenpopManagementWindow? _management;

    protected override void Open()
    {
        base.Open();

        if (EntMan.TryGetComponent<GenpopLockerComponent>(Owner, out var locker) &&
            locker.LinkedId is { } linked)
        {
            _management = this.CreateWindow<GenpopManagementWindow>();
            _management.OnRequest += SendMessage;
            _management.Load(EntMan.GetNetEntity(linked));
            return;
        }

        _menu = new(Owner, EntMan);

        _menu.OnConfigurationComplete += message =>
        {
            if (message.Record == null)
                SendPredictedMessage(message);
            else
                SendMessage(message);
            Close();
        };

        _menu.OnClose += Close;
        _menu.OpenCentered();
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        if (message is GenpopManageState state)
            _management?.Display(state);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;
        _menu?.Orphan();
        _menu = null;
        _management = null;
    }
}

