namespace SufiChain.SufiPlatform.FileManager.Blazor.Components.FileManager;

/// <summary>
/// Asset Manager list text and the file the context-menu download acts on.
/// </summary>
public static class FileItemPresentation
{
    public static string DisplayName(string? name, string? originalName)
    {
        var chosen = string.IsNullOrWhiteSpace(name) ? originalName : name;
        if (string.IsNullOrWhiteSpace(chosen))
        {
            return string.Empty;
        }

        if (HasExtension(chosen))
        {
            return chosen;
        }

        var extension = ExtensionOf(originalName);
        return string.IsNullOrEmpty(extension) ? chosen : chosen + extension;
    }

    public static Guid? DownloadFileId(Guid? menuFileId, int selectedFileCount, Guid selectedFileId)
    {
        if (menuFileId is { } id && id != Guid.Empty)
        {
            return id;
        }

        return selectedFileCount == 1 && selectedFileId != Guid.Empty ? selectedFileId : null;
    }

    private static bool HasExtension(string value)
    {
        var dot = value.LastIndexOf('.');
        return dot > 0 && dot < value.Length - 1 && !value[(dot + 1)..].Contains(' ');
    }

    private static string ExtensionOf(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !HasExtension(value))
        {
            return string.Empty;
        }

        return value[value.LastIndexOf('.')..];
    }
}
