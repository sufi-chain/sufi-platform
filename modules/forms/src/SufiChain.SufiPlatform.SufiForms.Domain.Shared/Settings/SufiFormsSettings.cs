namespace SufiChain.SufiPlatform.SufiForms.Settings;

/// <summary>
/// Setting names for the SufiForms module.
/// </summary>
public static class SufiFormsSettings
{
    public const string GroupName = "SufiForms";

    /// <summary>Maximum number of rows included in a single export CSV (integer).</summary>
    public const string MaxExportRows = GroupName + ".MaxExportRows";

    /// <summary>Maximum import file size in bytes (long).</summary>
    public const string MaxImportFileSizeBytes = GroupName + ".MaxImportFileSizeBytes";

    /// <summary>Sliding idle timeout for an agent fill session (TimeSpan).</summary>
    public const string AgentFillSessionIdleTimeout = GroupName + ".AgentFillSessionIdleTimeout";

    /// <summary>Tenant switch for agent form fill. Host feature SufiForms.AgentFill must also be on.</summary>
    public const string AgentFillEnabled = GroupName + ".AgentFillEnabled";
}
