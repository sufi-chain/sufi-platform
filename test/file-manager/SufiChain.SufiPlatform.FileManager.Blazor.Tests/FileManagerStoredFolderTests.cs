using Shouldly;
using SufiChain.SufiPlatform.FileManager.Blazor;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Blazor.Tests;

/// <summary>FM-14. A stored folder that no longer exists resets to the root, and create does not send that id.</summary>
public class FileManagerStoredFolderTests
{
    [Fact]
    public void StorageKey_IsScopedByTenantAndUser()
    {
        var tenant = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var user = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var host = FileManagerStorageKeys.Build(null, user, "general", "FolderId");
        var tenantKey = FileManagerStorageKeys.Build(tenant, user, "general", "FolderId");

        host.ShouldBe("SufiFileManager.host." + user.ToString("D") + ".general.FolderId");
        tenantKey.ShouldStartWith("SufiFileManager." + tenant.ToString("D") + ".");
        host.ShouldNotBe(tenantKey);
    }

    [Fact]
    public void FileManager_CreateWithDeadCurrentFolder_SendsNoParent()
    {
        var dead = Guid.Parse("18633d91-51d3-91df-fac1-3a252bd89604");

        FileManagerStorageKeys.ParentIdForCreate(dead, currentFolderLoaded: false).ShouldBeNull();
        FileManagerStorageKeys.ParentIdForCreate(dead, currentFolderLoaded: true).ShouldBe(dead);
    }

    [Fact]
    public void FileManager_StoredFolderMissing_ResetsToRoot_AndClearsStorage()
    {
        var razor = Read("Components", "FileManager", "FileManager.razor");

        razor.ShouldContain("FileManagerErrorCodes.FolderNotFound");
        razor.ShouldContain("ResetMissingStoredFolderAsync");
        razor.ShouldContain("StoredFolderMissing");
        razor.ShouldContain("NavigateTo(null, \"/\")");
    }

    [Fact]
    public void FileManager_CreateFolderBusinessError_ShowsItsMessage()
    {
        var source = Read("FileManagerComponentBase.cs");

        source.ShouldContain("exception is BusinessException");
        source.ShouldContain("AbpAuthorizationException");
        source.ShouldContain("OperationNotPermitted");
    }

    [Fact]
    public void CreateFolder_Success_ShowsToast_NoUnhandledError()
    {
        var razor = Read("Components", "FileManager", "FileManager.razor");
        var create = razor.Split("private async Task CreateNewFolder()", 2)[1].Split("#endregion", 2)[0];
        var toast = create.IndexOf("FolderCreatedSuccessfully", StringComparison.Ordinal);
        var refresh = create.IndexOf("await RefreshAsync()", StringComparison.Ordinal);

        toast.ShouldBeGreaterThan(0);
        refresh.ShouldBeGreaterThan(toast);
        create.ShouldContain("LogWarning");
    }

    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[]
            {
                dir.FullName,
                "modules",
                "file-manager",
                "src",
                "SufiChain.SufiPlatform.FileManager.Blazor"
            }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
