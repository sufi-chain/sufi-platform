using System.IO;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormUploadAndRecordTimeTests
{
    [Fact]
    public void UploadIntoForeignStructureFolder_FaCulture_MessageIsLocalizedFaText()
    {
        var service = Read("sufi-platform/modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Application/FileItems/FileItemAppService.cs");
        service.ShouldContain("LocalizationResource = typeof(SufiFileManagerResource)");
        service.ShouldContain("L[\"UploadFolderStructureMismatch\"]");
        Read("sufi-platform/modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Domain.Shared/Localization/FileManager/fa.json")
            .ShouldContain("این پوشه به ساختار فایل دیگری تعلق دارد");
    }

    [Fact]
    public void FileUploader_StructureWithOwnLocalizationResource_ShowsResolvedDescription()
    {
        var razor = Read("sufi-platform/modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Blazor/Components/Upload/FileUploader.razor");
        razor.ShouldContain("ResolveStructureDescription(_structure)");
        razor.ShouldNotContain("L[_structure.Description]");
    }

    [Fact]
    public void RecordsGrid_FaCulture_CreatedAtHeaderLocalized_AndUserTime()
    {
        var page = Read("modules/forms/src/SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor");
        page.ShouldContain("SufiUserTime");
        page.ShouldNotContain("CreationTime.ToString(\"yyyy-MM-dd HH:mm\")");
        Read("modules/forms/src/SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/fa.json")
            .ShouldContain("\"CreatedAt\": \"تاریخ ایجاد\"");
        Read("modules/forms/src/SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/en.json")
            .ShouldContain("\"CreatedAt\": \"Created at\"");
        Read("modules/forms/src/SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/ar.json")
            .ShouldContain("\"CreatedAt\": \"تاريخ الإنشاء\"");
        Read("modules/forms/src/SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/es.json")
            .ShouldContain("\"CreatedAt\": \"Fecha de creación\"");
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
