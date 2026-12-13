using System.Globalization;
using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Pages;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

public class DealBoardAndActivityUiTests
{
    [Fact]
    public void Deal_drop_accepts_guid_strings()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        Pages.Deals.TryParseDealId(id, out var fromGuid).ShouldBeTrue();
        fromGuid.ShouldBe(id);
        Pages.Deals.TryParseDealId(id.ToString(), out var fromString).ShouldBeTrue();
        fromString.ShouldBe(id);
        Pages.Deals.TryParseDealId("not-a-guid", out _).ShouldBeFalse();
    }

    [Fact]
    public void Activity_occurred_at_formats_in_tehran_not_utc()
    {
        WithInvariantCulture(() =>
        {
            var utc = new DateTime(2026, 11, 21, 18, 18, 0, DateTimeKind.Utc);
            var zone = UserTimeZoneDisplay.Resolve("Asia/Tehran");
            var formatted = UserTimeZoneDisplay.Format(utc, "g", zone, CultureInfo.InvariantCulture);
            formatted.ShouldContain("21:48");
            formatted.ShouldNotContain("18:18");
            formatted.ShouldNotContain("6:18");
        });
    }

    [Fact]
    public void Deals_page_loads_in_OnInitializedAsync_not_firstRender_only()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Blazor", "Pages", "Deals.razor.cs"));
        source.ShouldContain("OnInitializedAsync");
        source.ShouldContain("EnsureLoadedAsync");
        source.ShouldNotContain("if (firstRender)");
    }

    [Fact]
    public void Confirm_delete_exists_in_four_cultures()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = ReadTexts(FindRepoFile(
                "src", "SufiChain.SufiPlatform.SufiCRM.Domain.Shared",
                "Localization", "Crm", culture + ".json"));
            texts.ShouldContainKey("ConfirmDeleteDeal");
            texts.ShouldContainKey("DealDropFailed");
            texts.ShouldContainKey("Delete");
            texts["ConfirmDeleteDeal"].ShouldNotBeNullOrWhiteSpace();
        }
    }

    private static void WithInvariantCulture(Action action)
    {
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    private static Dictionary<string, string> ReadTexts(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (!property.Name.Equals("texts", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in property.Value.EnumerateObject())
            {
                texts[item.Name] = item.Value.GetString() ?? string.Empty;
            }

            return texts;
        }

        throw new InvalidOperationException("No texts object in " + path);
    }

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            var nested = Path.Combine(new[] { dir.FullName, "modules", "crm" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
