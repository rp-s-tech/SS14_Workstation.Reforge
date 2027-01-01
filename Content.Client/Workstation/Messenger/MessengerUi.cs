using Content.Client.UserInterface.Fragments;
using Content.Shared.Workstation.Messenger;
using Robust.Client.UserInterface;

namespace Content.Client.Workstation.Messenger;

public sealed partial class MessengerUi : UIFragment
{
    private MessengerFragment? _fragment;

    public override Control GetUIFragmentRoot() => _fragment!;

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        // The PDA calls Setup again when its program list changes, even for the active tab.
        if (_fragment is { Parent: not null } && _fragment.Loader == userInterface)
            return;

        _fragment = new MessengerFragment { Loader = userInterface };
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is MessengerUiState messages && _fragment is { Disposed: false } fragment)
            fragment.ApplyState(messages);
    }
}
