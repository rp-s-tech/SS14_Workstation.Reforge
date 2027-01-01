using Content.Shared.Workstation.CrewBank;
using Content.Shared.Workstation.Messenger;
using Robust.Shared.Prototypes;

namespace Content.Shared.CartridgeLoader;

public sealed partial class CartridgeLoaderSystem
{
    public bool InstallMessenger(Entity<CartridgeLoaderComponent> ent)
        => InstallWorkstationProgram<MessengerCartridgeComponent>(ent, "WorkstationMessengerCartridge");

    public bool InstallCrewBank(Entity<CartridgeLoaderComponent> ent)
        => InstallWorkstationProgram<CrewBankCartridgeComponent>(ent, "WorkstationCrewBank");

    // Some PDAs ship full. Each bundled application reserves exactly its own slot.
    private bool InstallWorkstationProgram<T>(Entity<CartridgeLoaderComponent> ent, EntProtoId prototype)
        where T : IComponent
    {
        if (HasProgram<T>((ent.Owner, ent.Comp)))
            return false;

        ent.Comp.DiskSpace++;
        if (!InstallProgram(ent, prototype, deinstallable: false))
        {
            ent.Comp.DiskSpace--;
            return false;
        }

        Dirty(ent);
        return true;
    }
}
