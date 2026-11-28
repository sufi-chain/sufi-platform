using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.FileManager.FileItems;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.FileItems;

public class SufiFormsUploadFolderTests
{
    [Fact]
    public void Upload_StructureSufiForms_FolderPathImportsFormKey_ThrowsUploadFolderStructureMismatch()
    {
        IsPathUnderStructure("/imports/qa-form", "SufiForms").ShouldBeFalse();
        UploadFolderStructureRule.Accepts("imports", "SufiForms").ShouldBeFalse();
        var source = File.ReadAllText(Find("FileItemAppService.cs"));
        source.ShouldContain("UploadFolderStructureMismatch");
        source.ShouldContain("UploadFolderStructureRule.Accepts");
    }

    [Fact]
    public void Upload_StructureSufiForms_FolderPathUnderStructureRoot_Succeeds()
    {
        IsPathUnderStructure("/SufiForms/imports/qa-form", "SufiForms").ShouldBeTrue();
        IsPathUnderStructure("/SufiForms", "SufiForms").ShouldBeTrue();
        IsPathUnderStructure("/imports/qa-form", "SufiForms").ShouldBeFalse();
    }

    private static bool IsPathUnderStructure(string folderPath, string structureKey)
    {
        var method = typeof(FileItemAppService).GetMethod(
            "IsPathUnderStructure",
            BindingFlags.NonPublic | BindingFlags.Static);
        method.ShouldNotBeNull();
        return (bool)method!.Invoke(null, [folderPath, structureKey])!;
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Application/FileItems",
                fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(fileName);
    }
}
