using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Bank;

[CVarDefs]
public static class CrewBankCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.bank_enabled", true, CVar.SERVERONLY);

    /// <summary>Seconds of active service required for one salary payment.</summary>
    public static readonly CVarDef<int> SalaryInterval =
        CVarDef.Create("workstation.bank_salary_interval", 1800, CVar.SERVERONLY);

    public static readonly CVarDef<int> InitialBalance =
        CVarDef.Create("workstation.bank_initial_balance", 0, CVar.SERVERONLY);
}
