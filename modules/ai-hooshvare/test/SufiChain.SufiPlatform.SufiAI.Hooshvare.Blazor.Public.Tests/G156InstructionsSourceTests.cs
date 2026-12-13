using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// #340 G-156: prompts render with the right direction, the version is a caption (not an alert), both
/// labels use «دستور سامانه», and shortcut boxes put the UI language first with fixed fa/ar RTL, en/es LTR.
/// </summary>
public class G156InstructionsSourceTests
{
    private const string Blazor = "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/";
    private const string Editor = Blazor + "Pages/AI/Hooshvare/HooshvareEditorPage.razor";
    private const string Shortcuts = Blazor + "Components/HooshvareShortcutPromptsEditor";
    private const string FaJson = "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared/Localization/SufiAIHooshvare/fa.json";

    [Fact]
    public void System_prompt_is_dir_auto_and_version_is_a_caption()
    {
        var markup = Read(Editor);
        Assert.Contains("dir=\"auto\"", markup);
        Assert.DoesNotContain("<SbAlert Color=\"SbColor.Info\">@L[\"Hooshvare:PromptVersionLabel\"", markup);
        Assert.Contains("L[\"Hooshvare:PromptVersionLabel\", HooshvareDigits.ToUiDigits(_editPromptVersion)]", markup);
    }

    [Fact]
    public void Shortcut_boxes_order_and_direction()
    {
        var markup = Read(Shortcuts + ".razor");
        var code = Read(Shortcuts + ".razor.cs");
        Assert.Contains("OrderedCultures(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)", markup);
        Assert.Contains("dir=\"@CultureDirection(culture)\"", markup);
        Assert.Contains("DisplayOrder = [\"fa\", \"en\", \"ar\", \"es\"]", code);
        Assert.Contains("culture is \"fa\" or \"ar\" ? \"rtl\" : \"ltr\"", code);
    }

    [Fact]
    public void Fa_uses_dastur_samaneh_for_both_labels_and_never_prompt()
    {
        var json = Read(FaJson);
        Assert.Contains("\"Hooshvare:SystemPrompt\": \"دستور سامانه\"", json);
        Assert.Contains("\"Hooshvare:DiffField:SystemPrompt\": \"دستور سامانه\"", json);
        Assert.DoesNotContain("پرامپت سامانه", json);
        Assert.Contains("\"Hooshvare:PromptVersionLabel\": \"نسخهٔ {0}\"", json);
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
