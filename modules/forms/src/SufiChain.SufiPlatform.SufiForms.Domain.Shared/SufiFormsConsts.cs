namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// Shared length constants for SufiForms entities and DTOs.
/// </summary>
public static class SufiFormsConsts
{
    public const string ModuleName = "SufiForms";

    public const string TagLinkEntityType = "SufiForms.FormRecord";

    public const string DefaultTagScope = "sufiforms";

    public const int MaxKeyLength = 128;
    public const int MaxNameLength = 256;
    public const int MaxDisplayNameLength = 512;
    public const int MaxDescriptionLength = 2048;
    public const int MaxTagScopeLength = 256;
    public const int MaxSourceModuleLength = 256;
    public const int MaxExternalReferenceLength = 512;
    public const int MaxFilterSnapshotLength = 8192;
    public const int MaxErrorSummaryLength = 4096;
    public const int MaxValuesJsonLength = 65536;
    public const int MaxFieldOptionsJsonLength = 8192;
    public const int MaxFieldsJsonLength = 65536;

    /// <summary>Same length as a form field or page key. Branch targets use this limit.</summary>
    public const int MaxBranchTargetLength = MaxKeyLength;

    /// <summary>Matches the ChatBot branching core condition field length.</summary>
    public const int MaxConditionFieldLength = 64;

    /// <summary>Matches the ChatBot branching core condition value length.</summary>
    public const int MaxConditionValueLength = 512;

    /// <summary>Default maximum export rows if not configured via settings.</summary>
    public const int DefaultMaxExportRows = 50_000;

    /// <summary>Default maximum import file size in bytes (10 MB).</summary>
    public const long DefaultMaxImportFileSizeBytes = 10 * 1024 * 1024;

    /// <summary>
    /// Default idle timeout string for <see cref="Settings.SufiFormsSettings.AgentFillSessionIdleTimeout"/>.
    /// The session store reads the setting or options and does not use this constant.
    /// </summary>
    public const string DefaultAgentFillSessionIdleTimeout = "00:30:00";
}
