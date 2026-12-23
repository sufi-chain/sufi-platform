using System.IO;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Features;

public class FeaturesReleaseReviewTests
{
    [Fact]
    public void Solution_lists_the_current_Features_projects()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.Features.slnx", "modules/features"));
        slnx.ShouldContain("SufiChain.SufiPlatform.Features.Domain.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.FeatureManagement");
        foreach (var project in new[]
        {
            "SufiChain.SufiPlatform.Features.Application.Contracts",
            "SufiChain.SufiPlatform.Features.Application",
            "SufiChain.SufiPlatform.Features.Blazor",
            "SufiChain.SufiPlatform.Features.Domain.Shared",
            "SufiChain.SufiPlatform.Features.Domain",
            "SufiChain.SufiPlatform.Features.EntityFrameworkCore",
            "SufiChain.SufiPlatform.Features.HttpApi.Client",
            "SufiChain.SufiPlatform.Features.HttpApi",
            "SufiChain.SufiPlatform.Features.MongoDB"
        })
        {
            File.Exists(Find($"{project}/{project}.csproj", "modules/features/src")).ShouldBeTrue(project);
        }
    }

    [Fact]
    public void Permission_group_SufiFeatures_is_not_deleted()
    {
        var module = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Features.Application.Contracts/SufiFeaturesApplicationContractsModule.cs",
            "modules/features/src"));
        module.ShouldNotContain("DeletedPermissionGroups");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Features.Application.Contracts/FeaturesPermissions.cs",
                "modules/features/src"))
            .ShouldContain("GroupName = \"SufiFeatures\"");
    }

    [Fact]
    public void Feature_reads_keep_the_first_duplicate_name()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Features.Application/FeatureAppService.cs",
                "modules/features/src"))
            .ShouldContain("GroupBy(feature => feature.Name)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Features.Domain/FeaturesStore.cs",
                "modules/features/src"))
            .ShouldContain("GroupBy(item => item.Name)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.Features.Application/FeatureAppService.cs",
                "modules/features/src"))
            .ShouldContain("FeaturesDomainErrorCodes.ProviderPolicyMissing");
    }

    [Theory]
    [InlineData("en", "Feature Management", "Reset to Default")]
    [InlineData("fa", "مدیریت ویژگی‌ها", "بازنشانی به پیش‌فرض")]
    [InlineData("ar", "إدارة الميزات", "إعادة التعيين للافتراضي")]
    [InlineData("es", "Gestión de características", "Restablecer a los predeterminados")]
    public void Localization_keeps_one_menu_key_and_error_codes(string culture, string menu, string reset)
    {
        var json = File.ReadAllText(Find($"Localization/Features/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("texts");
        texts.GetProperty("Menu:Features").GetString().ShouldBe(menu);
        texts.GetProperty("ResetToDefault").GetString().ShouldBe(reset);
        texts.TryGetProperty("SufiChain.SufiPlatform.Features:InvalidFeatureValue", out var invalid).ShouldBeTrue();
        invalid.GetString().ShouldNotBeNullOrWhiteSpace();
        texts.TryGetProperty("SufiChain.SufiPlatform.Features:ProviderPolicyMissing", out var policy).ShouldBeTrue();
        policy.GetString().ShouldNotBeNullOrWhiteSpace();
        if (culture == "es")
        {
            texts.GetProperty("FeatureCountTitle").GetString().ShouldBe("{0} de {1} características definidas");
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.Features.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Features.Blazor/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative, "modules/features/src"))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }

        File.ReadAllText(Find("FodyWeavers.xml", "test/features/SufiChain.SufiPlatform.Features.Domain.Tests"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string anchor = "modules/features/src/SufiChain.SufiPlatform.Features.Domain.Shared")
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
