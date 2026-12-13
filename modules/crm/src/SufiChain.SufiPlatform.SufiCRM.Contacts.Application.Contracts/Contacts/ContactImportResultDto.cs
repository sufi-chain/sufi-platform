using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Result of a CSV contact import operation.
/// </summary>
public class ContactImportResultDto
{
    /// <summary>
    /// Total number of data rows processed (excluding the header row).
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Number of contacts successfully imported.
    /// </summary>
    public int ImportedCount { get; set; }

    /// <summary>
    /// Number of rows skipped (empty display name or parse errors).
    /// </summary>
    public int SkippedCount { get; set; }

    /// <summary>
    /// Per-row error messages collected during import.
    /// </summary>
    public List<string> Errors { get; set; } = new();
}
