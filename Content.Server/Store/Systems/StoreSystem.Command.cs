using System.Linq;
using Content.Server.Store.Components;
using Content.Server.Administration;
using Content.Shared.Administration;
using Content.Shared.FixedPoint;
using Content.Shared.Store;
using Content.Shared.Store.Components;
using Robust.Shared.Console;

namespace Content.Server.Store.Systems;

public sealed partial class StoreSystem
{
    [Dependency] private IConsoleHost _consoleHost = default!;

    public void InitializeCommand()
    {
        _consoleHost.RegisterCommand("addcurrency",
            Loc.GetString("ws-cmd-addcurrency-desc"),
            Loc.GetString("ws-cmd-addcurrency-help"),
            AddCurrencyCommand,
            AddCurrencyCommandCompletions);
    }

    [AdminCommand(AdminFlags.Fun)]
    private void AddCurrencyCommand(IConsoleShell shell, string argstr, string[] args)
    {
        if (args.Length != 3)
        {
            shell.WriteError(Loc.GetString("ws-cmd-addcurrency-count"));
            return;
        }

        if (!NetEntity.TryParse(args[0], out var uidNet) || !TryGetEntity(uidNet, out var uid) || !float.TryParse(args[2], out var id))
        {
            return;
        }

        var currency = args[1];
        if (!ProtoMan.HasIndex<CurrencyPrototype>(currency))
        {
            shell.WriteError(Loc.GetString("ws-cmd-addcurrency-unknown", ("currency", currency)));
            return;
        }

        if (!TryComp<StoreComponent>(uid, out var store))
            return;

        TryAddCurrency(new() { { currency, id } }, uid.Value, store);
    }

    private CompletionResult AddCurrencyCommandCompletions(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
        {
            var query = EntityQueryEnumerator<StoreComponent>();
            var allStores = new List<string>();
            while (query.MoveNext(out var storeuid, out _))
            {
                allStores.Add(storeuid.ToString());
            }
            return CompletionResult.FromHintOptions(allStores, Loc.GetString("ws-cmd-addcurrency-hint-uid"));
        }

        if (args.Length == 2 && NetEntity.TryParse(args[0], out var uidNet) && TryGetEntity(uidNet, out var uid))
        {
            if (TryComp<StoreComponent>(uid, out var store))
                return CompletionResult.FromHintOptions(store.CurrencyWhitelist.Select(p => p.ToString()),
                    Loc.GetString("ws-cmd-addcurrency-hint-currency"));
        }

        return CompletionResult.Empty;
    }
}
