namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

public class ComposerShortcutMenuClipTests
{
    [Fact]
    public void Shortcut_menu_opens_below_the_composer_and_is_not_clipped()
    {
        var markup = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareComposerShortcutMenu.razor"));
        var css = File.ReadAllText(Path.Combine(RepoRoot(),
            "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareComposerShortcutMenu.razor.css"));

        Assert.Contains("Placement=\"SbPlacement.BottomEnd\"", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Placement=\"SbPlacement.TopEnd\"", markup, StringComparison.Ordinal);
        Assert.Contains("z-index: 40", css, StringComparison.Ordinal);
        Assert.Contains("overflow: visible", css, StringComparison.Ordinal);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
