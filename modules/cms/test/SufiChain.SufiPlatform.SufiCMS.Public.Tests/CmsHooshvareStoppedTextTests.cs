using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsHooshvareStoppedTextTests
{
    [Theory]
    [InlineData("en", "Stopped.")]
    [InlineData("fa", "متوقف شد.")]
    [InlineData("ar", "تم الإيقاف.")]
    [InlineData("es", "Detenido.")]
    public void Stop_appends_a_localized_notice(string culture, string expected)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.Domain.Shared",
            "Localization", "Cms", culture + ".json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        document.RootElement.GetProperty("texts").GetProperty("CmsHooshvare:Stopped").GetString().ShouldBe(expected);

        var workspace = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.Blazor", "Components", "Editor", "CmsEditorWorkspace.razor.cs"));
        workspace.ShouldContain("Conversation?.Stop(L[\"CmsHooshvare:Stopped\"].Value)");
        var pane = File.ReadAllText(Path.Combine(
            root, "modules", "cms", "src",
            "SufiChain.SufiPlatform.SufiCMS.Blazor", "Components", "Hooshvare", "CmsHooshvarePane.razor.cs"));
        pane.ShouldContain("Conversation?.Stop(L[\"CmsHooshvare:Stopped\"].Value)");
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
