namespace SufiChain.SufiPlatform.SufiForms.FileStructure;

/// <summary>
/// Import and export files live under the SufiForms structure root so File Manager keeps them in that structure.
/// </summary>
public static class SufiFormsFileStructurePaths
{
    public static string Import(string? formKey) => Folder("imports", formKey);

    public static string Export(string? formKey) => Folder("exports", formKey);

    private static string Folder(string kind, string? formKey)
    {
        var key = (formKey ?? string.Empty).Trim().Trim('/');
        if (key.Contains('/') || key.Contains('\\') || key.Contains("..", System.StringComparison.Ordinal))
        {
            key = string.Empty;
        }

        return string.IsNullOrEmpty(key)
            ? "/SufiForms/" + kind
            : "/SufiForms/" + kind + "/" + key;
    }
}
