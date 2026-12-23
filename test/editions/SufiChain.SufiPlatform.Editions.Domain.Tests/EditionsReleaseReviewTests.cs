using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Editions;

public class EditionsReleaseReviewTests
{
    [Fact]
    public void Unique_name_and_code_indexes_filter_soft_deleted_rows()
    {
        var ef = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Editions.EntityFrameworkCore/EntityFrameworkCore/EditionsDbContextModelCreatingExtensions.cs",
            "modules/editions/src"));
        ef.ShouldContain("HasIndex(x => x.Name).IsUnique().HasFilter(\"[IsDeleted] = 0\")");
        ef.ShouldContain("HasIndex(x => x.Code).IsUnique().HasFilter(\"[IsDeleted] = 0\")");

        var mongo = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Editions.MongoDB/MongoDB/EditionsMongoDbContextExtensions.cs",
            "modules/editions/src"));
        mongo.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Validation_display_names_are_localized(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/Editions/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("texts");
        foreach (var key in new[] { "Field:EditionName", "Field:EditionDisplayName", "Field:EditionCode" })
        {
            texts.TryGetProperty(key, out var value).ShouldBeTrue($"{culture} is missing {key}");
            value.GetString().ShouldNotBeNullOrWhiteSpace($"{culture}.{key}");
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.Editions.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Editions.Blazor/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative, "modules/editions/src"))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }

        File.ReadAllText(Find("FodyWeavers.xml", "test/editions/SufiChain.SufiPlatform.Editions.Domain.Tests"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string anchor = "modules/editions/src/SufiChain.SufiPlatform.Editions.Domain.Shared")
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
