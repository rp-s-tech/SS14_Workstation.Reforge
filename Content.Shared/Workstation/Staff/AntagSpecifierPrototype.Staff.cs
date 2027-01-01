using Robust.Shared.Serialization;

namespace Content.Shared.Antag;

public sealed partial class AntagSpecifierPrototype : ISerializationHooks
{
    // Apply to the merged blacklist on both peers, including prototype reloads.
    // SecurityBlacklistedAntag and CommandBlacklistedAntag together form
    // MindshieldRestrictedAntag. Do not bar civilian mentors from rules that
    // exclude only one of those departments.
    void ISerializationHooks.AfterDeserialization()
    {
        if (JobBlacklist == null)
            return;

        var security = JobBlacklist.Contains("SecurityOfficer");
        var command = JobBlacklist.Contains("HeadOfPersonnel");
        if (security)
        {
            JobBlacklist.Add("SeniorOfficer");
            JobBlacklist.Add("Brigmedic");
        }

        if (command)
            JobBlacklist.Add("IAA");

        if (security && command)
        {
            JobBlacklist.Add("SeniorEngineer");
            JobBlacklist.Add("SeniorPhysician");
            JobBlacklist.Add("SeniorResearcher");
        }
    }
}
