namespace SufiChain.SufiPlatform.FileManager.Blazor;

/// <summary>
/// Browser storage keys for the file manager, scoped so a folder opened
/// under one tenant or user is not reused by another.
/// </summary>
public static class FileManagerStorageKeys
{
    public static string Build(Guid? tenantId, Guid? userId, string? structureKey, string name)
    {
        var tenant = tenantId?.ToString("D") ?? "host";
        var user = userId?.ToString("D") ?? "anonymous";
        var scope = string.IsNullOrWhiteSpace(structureKey) ? "default" : structureKey.Trim();
        return "SufiFileManager." + tenant + "." + user + "." + scope + "." + name;
    }

    public static Guid? ParentIdForCreate(Guid? currentFolderId, bool currentFolderLoaded) =>
        currentFolderLoaded ? currentFolderId : null;
}
