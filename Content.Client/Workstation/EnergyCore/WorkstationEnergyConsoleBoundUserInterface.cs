using Content.Shared.Workstation.EnergyCore;
using Robust.Client.UserInterface;

namespace Content.Client.Workstation.EnergyCore;

public sealed class WorkstationEnergyConsoleBoundUserInterface(EntityUid owner, Enum uiKey)
    : BoundUserInterface(owner, uiKey)
{
    private EnergyCoreWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<EnergyCoreWindow>();
        _window.OnToggle += SendMessage;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is WorkstationEnergyConsoleState readings)
            _window?.Display(readings);
    }
}
