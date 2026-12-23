using System;
using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager;

public class FileManagerReleaseReviewTests
{
    [Fact]
    public void Solution_lists_the_current_File_Manager_projects()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.FileManager.slnx", "modules/file-manager"));
        slnx.ShouldContain("SufiChain.SufiPlatform.FileManager.Domain.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.FileManager");
        slnx.ShouldNotContain("SufiChain.SufiAbp.BlobStoring.S3Provider");
        foreach (var project in new[]
        {
            "SufiChain.SufiPlatform.FileManager.Application.Contracts",
            "SufiChain.SufiPlatform.FileManager.Application",
            "SufiChain.SufiPlatform.FileManager.Blazor.Public",
            "SufiChain.SufiPlatform.FileManager.Blazor.Server",
            "SufiChain.SufiPlatform.FileManager.Blazor.WebAssembly",
            "SufiChain.SufiPlatform.FileManager.Blazor",
            "SufiChain.SufiPlatform.FileManager.Demo",
            "SufiChain.SufiPlatform.FileManager.Domain.Shared",
            "SufiChain.SufiPlatform.FileManager.Domain",
            "SufiChain.SufiPlatform.FileManager.EntityFrameworkCore",
            "SufiChain.SufiPlatform.FileManager.HttpApi.Client",
            "SufiChain.SufiPlatform.FileManager.HttpApi",
            "SufiChain.SufiPlatform.FileManager.MongoDB"
        })
        {
            File.Exists(Find($"{project}/{project}.csproj", "modules/file-manager/src")).ShouldBeTrue(project);
        }
    }

    [Fact]
    public void File_item_controller_uses_the_SufiFileManager_remote_service_name()
    {
        var controller = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.FileManager.HttpApi/Controllers/FileItemController.cs",
            "modules/file-manager/src"));
        controller.ShouldContain("RemoteService(Name = FileManagerRemoteServiceConsts.RemoteServiceName)");
        controller.ShouldContain("Area(FileManagerRemoteServiceConsts.ModuleName)");
        controller.ShouldNotContain("RemoteService(Name = \"FileManager\")");
    }

    [Fact]
    public void Share_page_uses_the_current_culture()
    {
        var controller = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.FileManager.HttpApi/Controllers/FileShareController.cs",
            "modules/file-manager/src"));
        controller.ShouldContain("CultureInfo.CurrentUICulture");
        controller.ShouldContain("ShareLinkExpired");
        controller.ShouldContain("ShareLinkInvalid");
        controller.ShouldNotContain("lang=\\\"fa\\\"");
    }

    [Fact]
    public void Mongo_quota_sum_ignores_soft_deleted_files()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.MongoDB/Repositories/MongoFileItemRepository.cs",
                "modules/file-manager/src"))
            .ShouldContain("{ \"IsDeleted\", false }");
    }

    [Fact]
    public void Folder_and_upload_failures_use_localized_error_codes()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/FileFolders/FolderAppService.cs",
                "modules/file-manager/src"))
            .ShouldContain("FileManagerErrorCodes.CannotRenameSystemFolders");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/FileItems/FileItemAppService.cs",
                "modules/file-manager/src"))
            .ShouldContain("FileManagerErrorCodes.UnsafeFileName");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/FileFolders/FileManagerAppService.cs",
                "modules/file-manager/src"))
            .ShouldContain("FileManagerErrorCodes.ZipDownloadNoFiles");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Localization_includes_release_error_codes_and_share_page_strings(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/FileManager/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("texts");
        foreach (var key in new[]
        {
            "SufiChain.SufiPlatform.FileManager:010011",
            "SufiChain.SufiPlatform.FileManager:020008",
            "SufiChain.SufiPlatform.FileManager:020009",
            "SufiChain.SufiPlatform.FileManager:020012",
            "SufiChain.SufiPlatform.FileManager:020013",
            "SufiChain.SufiPlatform.FileManager:020014",
            "SufiChain.SufiPlatform.FileManager:020015",
            "SufiChain.SufiPlatform.FileManager:020016",
            "SufiChain.SufiPlatform.FileManager:020017",
            "SufiChain.SufiPlatform.FileManager:040005",
            "SufiChain.SufiPlatform.FileManager:040006",
            "SufiChain.SufiPlatform.FileManager:060002",
            "ShareLinkExpired",
            "ShareLinkInvalid",
            "UploadRequiresPost",
            "ClipboardEmpty",
            "StorageConnectionSuccessful",
            "StoragePathAccessible",
            "StorageConnectionStringRequired",
            "StorageBasePathRequired",
            "StorageMinioCredentialsRequired",
            "StorageS3CredentialsRequired",
            "StorageUnknownProvider",
            "StorageConnectionFailed"
        })
        {
            texts.TryGetProperty(key, out var value).ShouldBeTrue(key);
            value.GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Mongo_context_applies_File_Manager_collection_and_index_configuration()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.MongoDB/MongoDB/FileManagerMongoDbContext.cs",
                "modules/file-manager/src"))
            .ShouldContain("modelBuilder.ConfigureSufiFileManager()");
    }

    [Fact]
    public void Stream_uploads_reject_unsafe_file_names_even_without_a_structure()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/FileItems/FileItemAppService.cs",
                "modules/file-manager/src"))
            .ShouldContain("EnsureSafeUploadFileName(input.FileName);");
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.FileManager.Application/FileItems/FileItemAppService.cs",
            "modules/file-manager/src"));
        var stream = source.IndexOf("UploadStreamCoreAsync", StringComparison.Ordinal);
        stream.ShouldBeGreaterThan(0);
        source.IndexOf("EnsureSafeUploadFileName(input.FileName);", stream, StringComparison.Ordinal)
            .ShouldBeGreaterThan(stream);
    }

    [Fact]
    public void Upload_controller_and_clipboard_messages_are_localized()
    {
        var controller = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.FileManager.HttpApi/Controllers/FileItemController.cs",
            "modules/file-manager/src"));
        controller.ShouldContain("L[FileManagerErrorCodes.NoFileProvided]");
        controller.ShouldContain("L[\"FileSizeExceedsMaximum\"");
        controller.ShouldContain("L[\"UploadRequiresPost\"]");
        controller.ShouldNotContain("No file provided");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/FileFolders/FileManagerAppService.cs",
                "modules/file-manager/src"))
            .ShouldContain("L[\"ClipboardEmpty\"]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.FileManager.Application/Storage/StorageConnectionTester.cs",
                "modules/file-manager/src"))
            .ShouldContain("StorageConnectionSuccessful");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.FileManager.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Blazor.Public/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Blazor.Server/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Blazor.WebAssembly/FodyWeavers.xml",
            "SufiChain.SufiPlatform.FileManager.Demo/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative, "modules/file-manager/src"))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    private static string Find(string relative, string anchor = "modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Domain.Shared")
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, anchor, relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
