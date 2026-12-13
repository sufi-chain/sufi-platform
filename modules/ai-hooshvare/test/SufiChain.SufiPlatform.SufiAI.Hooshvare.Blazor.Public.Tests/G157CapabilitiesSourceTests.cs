using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// #340 G-157: the capability flags and composer tools are switches, section titles carry an on/off chip,
/// web research limits are labelled fields with helper text and inline range errors, and the
/// hint links to the web research settings page.
/// </summary>
public class G157CapabilitiesSourceTests
{
    private const string Editor =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage";

    private const string WebFields =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Components/HooshvareWebResearchFields";

    [Theory]
    [InlineData("_editPersistChatSession")]
    [InlineData("_editUseRag")]
    [InlineData("_editUseMcpTools")]
    public void Capability_flags_are_switches(string field)
    {
        var markup = Read(Editor + ".razor");
        Assert.Contains($"<SbSwitch @bind-Value=\"{field}\"", markup);
        Assert.DoesNotContain($"<SbCheckbox @bind-Value=\"{field}\"", markup);
    }

    [Fact]
    public void Web_search_and_composer_tools_are_switches()
    {
        Assert.Contains("<SbSwitch Value=\"Options.UseWebSearch\"", Read(WebFields + ".razor"));
        var markup = Read(Editor + ".razor");
        foreach (var composer in new[] { "Emoji", "Audio", "Attachment", "Context" })
        {
            Assert.Contains($"<SbSwitch @bind-Value=\"_editAllowComposer{composer}\"", markup);
            Assert.DoesNotContain($"<SbCheckbox @bind-Value=\"_editAllowComposer{composer}\"", markup);
        }
    }

    [Fact]
    public void Section_titles_carry_on_off_chips()
    {
        var markup = Read(Editor + ".razor");
        Assert.Equal(3, Regex.Matches(markup, "<SbChip Size=\"SbSize.Sm\"[^>]*hooshvare-settings-status").Count);
        Assert.Contains("L[\"Hooshvare:SectionOn\"]", markup);
        Assert.Contains("L[\"Hooshvare:SectionOff\"]", markup);
        foreach (var flag in new[] { "_webOptions.UseWebSearch", "_editUseRag", "_editUseMcpTools" })
        {
            Assert.DoesNotContain($"<span class=\"hooshvare-settings-status\">@({flag} ?", markup);
        }
    }

    [Fact]
    public void Web_limits_have_help_inline_errors_and_settings_link()
    {
        var markup = Read(WebFields + ".razor");
        var code = Read(WebFields + ".razor.cs");
        Assert.DoesNotContain("InputNumber", markup);
        Assert.Contains("L[\"Hooshvare:WebSearchMaxResultsHelp\"]", markup);
        Assert.Contains("L[\"Hooshvare:WebSearchMaxPagesHelp\"]", markup);
        Assert.Contains("L[\"Hooshvare:OpenWebResearchSettings\"]", markup);
        Assert.Contains("\"/panel/admin/settings?section=web-research\"", code);
        Assert.Contains("L[\"Hooshvare:NumberOutOfRange\", min, max]", code);
        Assert.Contains("MaxResultsMin = 1", code);
        Assert.Contains("MaxResultsMax = 10", code);
        Assert.Contains("MaxPagesMin = 0", code);
        Assert.Contains("MaxPagesMax = 5", code);
    }

    [Fact]
    public void Out_of_range_limits_block_save()
    {
        var code = Read(Editor + ".razor.cs");
        Assert.Contains("HooshvareWebResearchFields.HasValidLimits(_webOptions)", code);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
