using Content.Shared.Workstation.Medical;
using Robust.Client.UserInterface;

namespace Content.Client.Workstation.Medical;

public sealed class MedicalRecordsConsoleBoundUserInterface(EntityUid owner, Enum uiKey)
    : BoundUserInterface(owner, uiKey)
{
    private MedicalRecordsWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<MedicalRecordsWindow>();
        _window.OnRequest += SendMessage;
        SendMessage(new MedicalRecordsRefresh());
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        switch (message)
        {
            case MedicalPrintResult print:
                _window?.ShowPrintResult(print);
                break;
            case MedicalRecordsConsoleState state:
                _window?.Display(state);
                break;
            case MedicalRecordsNoteAccepted result:
                _window?.CompleteNote(result);
                break;
        }
    }
}
