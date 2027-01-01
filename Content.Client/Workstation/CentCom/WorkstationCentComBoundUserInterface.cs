using Content.Shared.Workstation.CentCom;
using Robust.Client.UserInterface;

namespace Content.Client.Workstation.CentCom;

public sealed class WorkstationCentComBoundUserInterface(EntityUid owner, Enum uiKey)
    : BoundUserInterface(owner, uiKey)
{
    private CentComWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<CentComWindow>();
        _window.OnRequest += SendMessage;
        SendMessage(new WorkstationCentComMessage(CentComAction.Refresh, NetEntity.Invalid));
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        if (message is WorkstationCentComState state)
            _window?.Display(state);
    }
}
