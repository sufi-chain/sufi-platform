using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Localization;

public class LocalizationClearFiltersTests
{
    [Fact]
    public void Clear_filters_is_translated_and_persian_conversation_words_keep_the_joiner()
    {
        var root = FindRepoRoot();
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var path = Path.Combine(
                root,
                "modules", "localization", "src",
                "SufiChain.SufiPlatform.Localization.Domain.Shared",
                "Localization", "Localization", culture + ".json");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            document.RootElement.GetProperty("texts").GetProperty("ClearFilters").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        var page = File.ReadAllText(Path.Combine(
            root,
            "modules", "localization", "src",
            "SufiChain.SufiPlatform.Localization.Blazor",
            "Pages", "LocalizationTexts.razor"));
        page.ShouldContain("ClearFilters");

        var code = File.ReadAllText(Path.Combine(
            root,
            "modules", "localization", "src",
            "SufiChain.SufiPlatform.Localization.Blazor",
            "Pages", "LocalizationTexts.razor.cs"));
        code.ShouldContain("request.CancellationToken.ThrowIfCancellationRequested()");

        foreach (var file in Directory.EnumerateFiles(root, "fa.json", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            text.ShouldNotContain("گفتگو");
            text.ShouldNotContain("پرامپت");
            text.ShouldNotContain("دستور\u200c");
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("SufiChain.SufiPlatform.slnx");
    }
}
