using Content.Shared.Atmos.Components;

namespace Content.Shared.UserInterface;

public sealed partial class ActivatableUISystem
{
    // Sharing the read-only monitor is a runtime rule. Never rewrite the map's serialized settings.
    public bool RequiresExclusiveUser(Entity<ActivatableUIComponent> ent) =>
        ent.Comp.SingleUser &&
        !(ent.Comp.Key is AtmosMonitoringConsoleUiKey.Key && HasComp<AtmosMonitoringConsoleComponent>(ent));
}
