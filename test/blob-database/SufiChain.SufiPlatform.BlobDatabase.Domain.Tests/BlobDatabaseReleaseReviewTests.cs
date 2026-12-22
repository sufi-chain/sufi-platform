using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.BlobDatabase;

public class BlobDatabaseReleaseReviewTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Content_too_large_key_exists(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/BlobDatabase/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("texts")
            .TryGetProperty(BlobDatabaseErrorCodes.BlobContentTooLarge, out _)
            .ShouldBeTrue();
    }

    [Fact]
    public void Solution_lists_current_blob_database_projects()
    {
        var slnx = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.BlobDatabase.slnx",
            "modules/blob-database"));
        slnx.ShouldContain("SufiChain.SufiPlatform.BlobDatabase.Domain");
        slnx.ShouldContain("SufiChain.SufiPlatform.BlobDatabase.Domain.Tests");
        slnx.ShouldNotContain("SufiChain.SufiAbp.BlobStoring.Database");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.BlobDatabase.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.BlobDatabase.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.BlobDatabase.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.BlobDatabase.MongoDB/FodyWeavers.xml"
        })
        {
            var xml = File.ReadAllText(Find(relative, "modules/blob-database/src"));
            xml.ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Oversized_content_uses_the_localized_error_code()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.BlobDatabase.Domain/DatabaseBlob.cs",
            "modules/blob-database/src"));
        source.ShouldContain("BlobDatabaseErrorCodes.BlobContentTooLarge");
        source.ShouldNotContain("Blob content size cannot be more than");
    }

    private static string Find(string relative, string anchor = "modules/blob-database/src/SufiChain.SufiPlatform.BlobDatabase.Domain.Shared")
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
