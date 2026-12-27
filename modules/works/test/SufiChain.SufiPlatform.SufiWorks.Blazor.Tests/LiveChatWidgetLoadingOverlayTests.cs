using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// #459: the widget's "Loading chat…" overlay must hide once the iframe loads.
/// <c>.sufi-lc-loading { display: grid }</c> overrides the UA <c>[hidden]</c> rule,
/// so the explicit <c>[hidden] { display: none !important }</c> rule must cover it.
/// </summary>
public class LiveChatWidgetLoadingOverlayTests
{
    private const string Project = "SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor";

    [Theory]
    [InlineData(".sufi-lc-loading")]
    [InlineData(".sufi-lc-frame")]
    [InlineData(".sufi-lc-error")]
    [InlineData(".sufi-lc-panel-bar")]
    public void Hidden_rule_covers_element(string selector)
    {
        var css = File.ReadAllText(FindSourceFile(Path.Combine("wwwroot", "css", "livechat-widget.css")));
        var rules = Regex.Matches(css, @"(?<sel>[^{}]+)\{(?<body>[^}]*)\}");
        var hiddenRule = rules.FirstOrDefault(m =>
            Regex.IsMatch(m.Groups["body"].Value, @"display\s*:\s*none\s*!important") &&
            m.Groups["sel"].Value.Split(',').Any(s => s.Trim().EndsWith(selector + "[hidden]", StringComparison.Ordinal)));
        hiddenRule.ShouldNotBeNull($"{selector}[hidden] must be in a display:none !important rule");
    }

    [Fact]
    public void Iframe_load_handler_hides_loading_overlay()
    {
        var js = File.ReadAllText(FindSourceFile(Path.Combine("wwwroot", "js", "livechat-widget.js")));
        js.ShouldMatch(@"loading\.hidden\s*=\s*true;\s*loading\.style\.display\s*=\s*""none"";");
        js.ShouldContain("livechat-widget.css?v=");
    }

    private static string FindSourceFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", Project, relativePath);
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException(relativePath);
    }
}
