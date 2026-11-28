using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.Permissions;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager;

/// <summary>FM-10. Upload lookups use the media-items permission. Structure admin stays on CRUD.</summary>
public class FileStructureUploadPermissionTests
{
    [Fact]
    public void GetUploadOptions_WithFileItemsDefault_Allowed()
    {
        Policies(nameof(FileStructureAppService.GetUploadOptionsAsync))
            .ShouldContain(FileManagerPermissions.FileItems.Default);
        Policies(nameof(FileStructureAppService.GetByKeyAsync))
            .ShouldContain(FileManagerPermissions.FileItems.Default);
        ClassPolicies().ShouldNotContain(FileManagerPermissions.FileStructures.Default);
    }

    [Fact]
    public void FileStructures_Crud_StillNeedsStructuresPermission()
    {
        Policies(nameof(FileStructureAppService.CreateAsync))
            .ShouldContain(FileManagerPermissions.FileStructures.Create);
        Policies(nameof(FileStructureAppService.UpdateAsync))
            .ShouldContain(FileManagerPermissions.FileStructures.Update);
        Policies(nameof(FileStructureAppService.ResetToDefaultAsync))
            .ShouldContain(FileManagerPermissions.FileStructures.Update);
        Policies(nameof(FileStructureAppService.ExistsAsync))
            .ShouldContain(FileManagerPermissions.FileStructures.Default);
    }

    private static string?[] Policies(string name) =>
        typeof(FileStructureAppService).GetMethod(name)!
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Select(attribute => attribute.Policy)
            .ToArray();

    private static string?[] ClassPolicies() =>
        typeof(FileStructureAppService).GetCustomAttributes<AuthorizeAttribute>(inherit: false)
            .Select(attribute => attribute.Policy)
            .ToArray();
}
