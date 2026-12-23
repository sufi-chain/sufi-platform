using System.IO;
using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Settings;
using Volo.Abp.Application.Services;
using Xunit;

namespace SufiChain.SufiPlatform.Dashboard;

public class DashboardReleaseReviewTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Product_cultures_include_dashboard_error_and_settings_keys(string culture)
    {
        var texts = LoadTexts(culture);
        foreach (var key in new[]
        {
            "SufiDashboard:ShortcutNotAvailable",
            "SufiDashboard:ShortcutLimitReached",
            "SufiDashboard:ShortcutStorageFull",
            "SufiDashboard:NotAuthenticated",
            "SufiDashboard:CacheMinutesOutOfRange",
            "Loading",
            "SettingsSavedSuccessfully"
        })
        {
            texts.TryGetProperty(key, out var value).ShouldBeTrue($"{culture} is missing {key}");
            value.GetString().ShouldNotBeNullOrWhiteSpace($"{culture}.{key}");
        }
    }

    [Fact]
    public void Spanish_dashboard_ui_strings_are_not_machine_mistranslations()
    {
        var texts = LoadTexts("es");
        texts.GetProperty("Dashboard:Show").GetString().ShouldBe("Mostrar");
        texts.GetProperty("Dashboard:Hide").GetString().ShouldBe("Ocultar");
        texts.GetProperty("Dashboard:Widgets:Pin").GetString().ShouldBe("Fijar");
        texts.GetProperty("Metric:CMS:TotalScrolls").GetString().ShouldBe("Desplazamientos totales");
        texts.GetProperty("Metric:HelpDesk:TotalTickets").GetString().ShouldBe("Tickets totales");
        texts.GetProperty("Dashboard:TopItems").GetString().ShouldBe("Elementos principales");
        texts.GetProperty("Metric:SufiComChat:PromptTokens").GetString().ShouldBe("Tokens de prompt");
    }

    [Fact]
    public void Exception_codes_map_onto_the_dashboard_resource()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Dashboard.Domain.Shared/SufiDashboardDomainSharedModule.cs",
            "modules/dashboard/src"));
        source.ShouldContain("MapCodeNamespace(\"SufiDashboard\"");
    }

    [Fact]
    public void Cache_minutes_validation_uses_the_localized_error_code()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.Dashboard.Application/Settings/DashboardSettingsAppService.cs",
            "modules/dashboard/src"));
        source.ShouldContain("SufiDashboard:CacheMinutesOutOfRange");
        source.ShouldNotContain("Cache minutes must be between 1 and 1440.");
    }

    [Fact]
    public void Dashboard_contracts_are_application_services()
    {
        typeof(IDashboardAppService).GetInterfaces().ShouldContain(typeof(IApplicationService));
        typeof(IDashboardShortcutAppService).GetInterfaces().ShouldContain(typeof(IApplicationService));
        typeof(IDashboardSettingsAppService).GetInterfaces().ShouldContain(typeof(IApplicationService));
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.Dashboard.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Dashboard.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Dashboard.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Dashboard.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.Dashboard.Blazor/FodyWeavers.xml"
        })
        {
            var xml = File.ReadAllText(Find(relative, "modules/dashboard/src"));
            xml.ShouldContain("ContinueOnCapturedContext=\"false\"");
        }

        File.ReadAllText(Find("FodyWeavers.xml", "test/dashboard/SufiChain.SufiPlatform.Dashboard.Application.Tests"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static JsonElement LoadTexts(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/Dashboard/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("Texts", out var texts) ||
            document.RootElement.TryGetProperty("texts", out texts))
        {
            return texts.Clone();
        }

        throw new InvalidOperationException($"{culture} localization is missing Texts.");
    }

    private static string Find(string relative, string anchor = "modules/dashboard/src/SufiChain.SufiPlatform.Dashboard.Domain.Shared")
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
