using System;
using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

/// <summary>
/// #340 G-161: both AI editors use toasts for success, inline errors for validation,
/// «انصراف» for leaving, and confirm before resetting a hooshvare to defaults.
/// </summary>
public class G161EditorFeedbackSourceTests
{
    private const string HooshvareEditor =
        "modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage";

    private const string ModelEditor =
        "sufi-platform/modules/ai/src/SufiChain.SufiPlatform.SufiAI.Blazor/Pages/AI/ModelConfigurationEditor";

    [Fact]
    public void Hooshvare_editor_uses_toasts_inline_errors_and_reset_confirm()
    {
        var code = Read(HooshvareEditor + ".razor.cs");
        var markup = Read(HooshvareEditor + ".razor");

        Assert.DoesNotContain("Message.SuccessAsync", code);
        Assert.DoesNotContain("Message.ErrorAsync", code);
        Assert.Contains("Notify.SuccessAsync(L[\"Hooshvare:Saved\"])", code);
        Assert.Contains("Notify.SuccessAsync(L[\"Hooshvare:CreateSuccess\"])", code);
        Assert.Contains("Message.ConfirmAsync(", code);
        Assert.Contains("OnClick=\"@ConfirmResetToDefaultAsync\"", markup);
        Assert.Contains("L[\"Hooshvare:Leave\"]", markup);
        Assert.Contains("L[\"Hooshvare:DefaultsLoaded\"]", markup);
    }

    [Fact]
    public void Model_configuration_editor_uses_toasts_and_inline_errors()
    {
        var code = Read(ModelEditor + ".razor.cs");
        var markup = Read(ModelEditor + ".razor");

        Assert.DoesNotContain("Message.SuccessAsync", code);
        Assert.DoesNotContain("Message.ErrorAsync", code);
        Assert.Contains("Notify.SuccessAsync(L[\"ConfigurationUpdated\"])", code);
        Assert.Contains("L[\"EditorLeave\"]", markup);
        Assert.Contains("@_formError", markup);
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
