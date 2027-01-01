using Content.Client.UserInterface.Fragments;
using Content.Shared.Workstation.CrewBank;
using Robust.Client.UserInterface;

namespace Content.Client.Workstation.CrewBank;

public sealed partial class CrewBankUi : UIFragment
{
    private CrewBankFragment? _fragment;

    public override Control GetUIFragmentRoot() => _fragment!;

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        // A program list refresh calls Setup again without replacing the attached control.
        if (_fragment is { Parent: not null } && _fragment.Loader == userInterface)
            return;

        _fragment = new CrewBankFragment { Loader = userInterface };
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is CrewBankUiState account && _fragment is { Disposed: false } fragment)
            fragment.ApplyState(account);
    }
}
