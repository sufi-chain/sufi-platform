namespace SufiChain.SufiPlatform.SufiForms.FileStructure;

/// <summary>
/// Well-known FileManager structure keys used by the SufiForms module.
/// </summary>
public static class SufiFormsFileStructureKeys
{
    /// <summary>
    /// Shared structure for form record import/export CSV files.
    /// Scope by folder path: <c>/SufiForms/exports/{formKey}</c> and <c>/SufiForms/imports/{formKey}</c>.
    /// </summary>
    public const string ImportExport = "SufiForms";
}
