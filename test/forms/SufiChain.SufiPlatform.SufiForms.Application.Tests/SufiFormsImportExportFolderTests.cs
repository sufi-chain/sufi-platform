using System.IO;
using Shouldly;
using SufiChain.SufiPlatform.SufiForms.FileStructure;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class SufiFormsImportExportFolderTests
{
    [Fact]
    public void ImportDialog_FolderPath_IsUnderSufiFormsStructureRoot()
    {
        SufiFormsFileStructurePaths.Import("qa-form").ShouldBe("/SufiForms/imports/qa-form");
        SufiFormsFileStructurePaths.Import(null).ShouldBe("/SufiForms/imports");
        Read("SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor.cs")
            .ShouldContain("SufiFormsFileStructurePaths.Import");
    }

    [Fact]
    public void ExportJob_UploadsResultUnderSufiFormsStructureRoot()
    {
        SufiFormsFileStructurePaths.Export("qa-form").ShouldBe("/SufiForms/exports/qa-form");
        Read("SufiChain.SufiPlatform.SufiForms.Application/Jobs/FormRecordExportJob.cs")
            .ShouldContain("SufiFormsFileStructurePaths.Export");
    }

    [Fact]
    public void ImportJob_ErrorReport_UploadsUnderSufiFormsStructureRoot()
    {
        SufiFormsFileStructurePaths.Import("qa-form").ShouldBe("/SufiForms/imports/qa-form");
        Read("SufiChain.SufiPlatform.SufiForms.Application/Jobs/FormRecordImportJob.cs")
            .ShouldContain("SufiFormsFileStructurePaths.Import");
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "pro-modules/forms/src", relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
