using System.IO;
using System.Text.Json;
using Shouldly;
using Volo.Abp.Application.Services;
using Xunit;

namespace SufiChain.SufiPlatform.Branding;

public class BrandingReleaseReviewTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Product_cultures_include_branding_keys(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/Branding/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("Texts");
        texts.TryGetProperty("ManualUrlPlaceholder", out _).ShouldBeTrue();
        texts.GetProperty("ThemeColor:Invalid").GetString()!.ShouldContain("#RRGGBBAA");
        texts.GetProperty("Permission:Branding").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Persian_branding_permission_uses_branding_wording()
    {
        var json = File.ReadAllText(Find("Localization/Branding/fa.json"));
        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("Texts").GetProperty("Permission:Branding").GetString()
            .ShouldBe("برندینگ");
    }

    [Fact]
    public void Branding_resource_inherits_settings_loading_strings()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Branding.Domain.Shared/SufiBrandingDomainSharedModule.cs",
            "modules/branding/src"));
        source.ShouldContain("typeof(SufiSettingsResource)");
    }

    [Fact]
    public void Logo_field_placeholder_is_localized()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Branding.Blazor/Settings/BrandLogoField.razor",
            "modules/branding/src"));
        source.ShouldContain("L[\"ManualUrlPlaceholder\"]");
        source.ShouldNotContain("Placeholder=\"https://...\"");
    }

    [Fact]
    public void Tenant_branding_contract_is_an_application_service()
    {
        typeof(Branding.ITenantBrandingAppService).GetInterfaces()
            .ShouldContain(typeof(IApplicationService));
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.Branding.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Branding.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Branding.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Branding.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Branding.Blazor/FodyWeavers.xml"
        })
        {
            var xml = File.ReadAllText(Find(relative, "modules/branding/src"));
            xml.ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    private static string Find(string relative, string anchor = "modules/branding/src/SufiChain.SufiPlatform.Branding.Domain.Shared")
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
