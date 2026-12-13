using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Components;
using Xunit;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Public;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class LiveChatEmbedPaletteTests
{
    [Fact]
    public void LiveChatEmbedTheme_ParsePalette_ValidValues()
    {
        var palette = LiveChatEmbedTheme.ParsePalette(
            "/support/chat?embed=1&lcPrimary=%237c3aed&lcAccent=%2322d3ee&lcBg=%23050712&lcSurface=rgba(255%2C%20255%2C%20255%2C%200.06)");

        Assert.NotNull(palette);
        Assert.Equal("#7c3aed", palette!.Primary);
        Assert.Equal("#22d3ee", palette.Accent);
        Assert.Equal("#050712", palette.Background);
        Assert.Equal("rgba(255, 255, 255, 0.06)", palette.Surface);
    }

    [Fact]
    public void ParsePalette_InvalidValue_FallsBackToNull()
    {
        var palette = LiveChatEmbedTheme.ParsePalette("/support/chat?embed=1&lcPrimary=red%3B%7Dbody%7Bdisplay%3Anone&lcAccent=%2322d3ee");

        Assert.NotNull(palette);
        Assert.Null(palette!.Primary);
        Assert.Equal("#22d3ee", palette.Accent);
        Assert.Null(LiveChatEmbedTheme.ParsePalette("/support/chat?embed=1"));
    }

    [Fact]
    public void Shell_WithEmbedPalette_SetsCssVariables()
    {
        var code = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor.cs");
        var css = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor.css");
        Assert.Contains("ParsePalette", code, StringComparison.Ordinal);
        Assert.Contains("livechat-visitor-shell--branded", css, StringComparison.Ordinal);
        Assert.Contains("--lc-bg", css, StringComparison.Ordinal);
        Assert.Contains("--lc-accent", css, StringComparison.Ordinal);
        Assert.Contains("--lc-surface", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Shell_NoPalette_SameMarkupAsToday()
    {
        var css = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor.css");
        var shell = css.IndexOf(".livechat-visitor-shell {", StringComparison.Ordinal);
        var branded = css.IndexOf(".livechat-visitor-shell--branded {", StringComparison.Ordinal);
        Assert.True(shell >= 0 && branded > shell);
        var beforeBrand = css[..branded];
        Assert.DoesNotContain("--lc-bg", beforeBrand, StringComparison.Ordinal);
        Assert.DoesNotContain("--lc-accent", beforeBrand, StringComparison.Ordinal);
    }

    [Fact]
    public void Snippet_DocumentsTheExamplePalette()
    {
        var snippet = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Components/LiveChatEmbedSnippet.cs");
        Assert.Contains("#050712", snippet, StringComparison.Ordinal);
        Assert.Contains("#7c3aed", snippet, StringComparison.Ordinal);
        Assert.Contains("#22d3ee", snippet, StringComparison.Ordinal);
        Assert.Contains("rgba(255, 255, 255, 0.06)", snippet, StringComparison.Ordinal);
        _ = LiveChatEmbedSnippet.BuildScriptSnippet("https://example.test", "token");
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), path);
        return File.ReadAllText(path);
    }
}
