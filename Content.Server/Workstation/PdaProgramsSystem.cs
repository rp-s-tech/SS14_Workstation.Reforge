using Content.Server.Workstation.Bank;
using Content.Shared.CartridgeLoader;
using Content.Shared.Containers;
using Content.Shared.PDA;

namespace Content.Server.Workstation;

public sealed partial class PdaProgramsSystem : EntitySystem
{
    [Dependency] private CartridgeLoaderSystem _loader = default!;
    [Dependency] private CrewBankSystem _bank = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PdaComponent, MapInitEvent>(OnPdaInit, after: new[] { typeof(ContainerFillSystem) });
    }

    private void OnPdaInit(EntityUid uid, PdaComponent component, MapInitEvent args)
    {
        if (!TryComp<CartridgeLoaderComponent>(uid, out var loader))
            return;

        _loader.InstallMessenger((uid, loader));
        if (_bank.Enabled)
            _loader.InstallCrewBank((uid, loader));
    }
}
