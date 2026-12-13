using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// #340 G-158 (+ SP-13): model choice is a switch with its own chip, one status line built from the
/// selectable-route count replaces the two alerts, and an empty «دما» shows the provider default
/// instead of a fake 0.7.
/// </summary>
public class G158ModelStyleSourceTests
{
    private const string Editor =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage";

    [Fact]
    public void Model_choice_is_a_switch_with_status_chip()
    {
        var markup = Read(Editor + ".razor");
        Assert.Contains("<SbSwitch @bind-Value=\"_editAllowUserModelSelection\"", markup);
        Assert.Contains("L[\"Hooshvare:ModelSelectionStatusOn\"]", markup);
        Assert.Contains("L[\"Hooshvare:ModelSelectionStatusOff\"]", markup);
        Assert.DoesNotContain("@(_editAllowUserModelSelection ? L[\"Enabled\"] : L[\"Disabled\"])", markup);
    }

    [Fact]
    public void One_status_line_replaces_the_route_alerts()
    {
        var markup = Read(Editor + ".razor");
        var code = Read(Editor + ".razor.cs");
        Assert.DoesNotContain("L[\"Hooshvare:NoSelectableChatRoutes\"]", markup);
        Assert.DoesNotContain("L[\"Hooshvare:ModelSelectorNeedMoreRoutes\"]", markup);
        Assert.Contains("L[\"Hooshvare:SelectableRoutesCount\", ToLocalDigits(SelectableChatRoutes.Count)]", markup);
        Assert.Contains("L[\"Hooshvare:SelectorVisible\"]", markup);
        Assert.Contains("L[\"Hooshvare:OpenModelConfigurations\"]", markup);
        Assert.Contains("/panel/admin/ai/workspaces/{_editWorkspaceId}/model-configurations", code);
        Assert.Contains("MinSelectableChatRoutes = 2", code);
    }

    [Fact]
    public void Empty_temperature_shows_provider_default_not_fake_point_seven()
    {
        var markup = Read(Editor + ".razor");
        var code = Read(Editor + ".razor.cs");
        Assert.DoesNotContain("?? 0.7f", code);
        Assert.DoesNotContain("Placeholder=\"0.7\"", markup);
        Assert.Contains("L[\"Hooshvare:TemperatureProviderDefault\"]", markup);
        Assert.Contains("L[\"Hooshvare:TemperatureHelp\"]", markup);
        Assert.Contains("L[\"Hooshvare:TemperatureOutOfRange\"]", markup);
        Assert.Contains("parsed is < 0f or > 2f", code);
        Assert.Contains("SetTemperature(_storedRuntimeOptions.Temperature)", code);
        Assert.Contains("SetTemperature(effective.Temperature)", code);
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
