using Content.Shared.Workstation.Messenger;

namespace Content.Shared.CartridgeLoader;

public sealed partial class CartridgeLoaderSystem
{
    /// <summary>
    /// Some PDAs ship with all eight slots occupied. Reserve a slot only for
    /// the preinstalled messenger, preserving the original free disk space.
    /// </summary>
    public bool InstallMessenger(Entity<CartridgeLoaderComponent> ent)
    {
        if (HasProgram<MessengerCartridgeComponent>((ent.Owner, ent.Comp)))
            return false;

        ent.Comp.DiskSpace++;
        if (!InstallProgram(ent, "WorkstationMessengerCartridge", deinstallable: false))
        {
            ent.Comp.DiskSpace--;
            return false;
        }

        Dirty(ent);
        return true;
    }
}
