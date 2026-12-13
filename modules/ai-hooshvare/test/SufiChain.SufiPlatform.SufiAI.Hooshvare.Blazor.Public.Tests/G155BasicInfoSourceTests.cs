using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// #340 G-155: basic info shows localized source module / purpose names with the raw code as an LTR caption,
/// one workspace helper line instead of the repeated alert, and switches for «فعال» / «عمومی».
/// </summary>
public class G155BasicInfoSourceTests
{
    private const string Editor =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage";

    [Fact]
    public void Source_module_and_static_purpose_render_localized_read_only_text()
    {
        var markup = Read(Editor + ".razor");
        var code = Read(Editor + ".razor.cs");
        Assert.DoesNotContain("<SbTextField @bind-Value=\"_editSourceModule\"", markup);
        Assert.Contains("ResolveCodeName(\"Hooshvare:SourceModule\", DisplaySourceModule)", markup);
        Assert.Contains("ResolveCodeName(\"Hooshvare:Purpose\", _editPurpose)", markup);
        Assert.Contains("<bdi dir=\"ltr\">@_editPurpose</bdi>", markup);
        Assert.Contains("<SbTextField @bind-Value=\"_editPurpose\" Label=\"@L[\"Hooshvare:Purpose\"]\" Required=\"true\" />", markup);
        Assert.Contains("localized.ResourceNotFound", code);
    }

    [Fact]
    public void Workspace_alert_is_replaced_by_one_helper_line()
    {
        var markup = Read(Editor + ".razor");
        Assert.DoesNotContain("@_selectedWorkspace.Provider / @_selectedWorkspace.Model", markup);
        Assert.Contains("<bdi dir=\"ltr\">@_selectedWorkspace.Provider</bdi>", markup);
        Assert.Contains("<bdi dir=\"ltr\">@_selectedWorkspace.Model</bdi>", markup);
        Assert.Contains("L[\"Hooshvare:WorkspaceInactive\"]", markup);
    }

    [Fact]
    public void Enabled_and_public_are_switches_with_public_help_on_edit_too()
    {
        var markup = Read(Editor + ".razor");
        Assert.Contains("<SbSwitch @bind-Value=\"_editIsEnabled\"", markup);
        Assert.Contains("<SbSwitch @bind-Value=\"_editIsPublic\" Label=\"@L[\"Hooshvare:IsPublic\"]\" HelperText=\"@L[\"Hooshvare:CreatePublicHelp\"]\" />", markup);
        Assert.DoesNotContain("<SbAlert Severity=\"SbAlertSeverity.Info\">@L[\"Hooshvare:CreatePublicHelp\"]</SbAlert>", markup);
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
