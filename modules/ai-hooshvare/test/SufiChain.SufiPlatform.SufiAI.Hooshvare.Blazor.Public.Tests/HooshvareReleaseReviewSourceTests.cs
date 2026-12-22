using System.IO;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Tests;

public class HooshvareReleaseReviewSourceTests
{
    [Fact]
    public void Selector_falls_back_to_localized_label_and_placeholder()
    {
        var markup = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareSelector.razor");
        var code = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareSelector.razor.cs");

        Assert.Contains("Label=\"@EffectiveLabel\"", markup);
        Assert.Contains("@EffectivePlaceholder", markup);
        Assert.Contains("L[\"Hooshvare:SelectorLabel\"]", code);
        Assert.Contains("L[\"Hooshvare:SelectorPlaceholder\"]", code);
        Assert.DoesNotContain("Select a hooshvare", code);
    }

    [Fact]
    public void Editor_toolbar_and_bridge_use_localized_ask_ai_strings()
    {
        var toolbar = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Editors/HooshvareEditorToolbarContributor.cs");
        var bridge = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Editors/HooshvareSbEditorAiBridge.cs");

        Assert.Contains("Hooshvare:AskAi", toolbar);
        Assert.DoesNotContain("Editor:AskAi", toolbar);
        Assert.DoesNotContain("LabelKey", toolbar);
        Assert.Contains("Hooshvare:AiNotConfigured", bridge);
        Assert.DoesNotContain("AI is not configured.", bridge);
    }

    [Fact]
    public void Unknown_model_family_uses_the_localized_model_label()
    {
        var mark = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareModelFamilyMark.razor");
        var selector = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public/Components/HooshvareModelSelector.razor.cs");

        Assert.Contains("Localizer[\"Hooshvare:Model\"]", mark);
        Assert.Contains("L[\"Hooshvare:Model\"]", selector);
        Assert.Contains("HooshvareModelFamily.Other", mark);
        Assert.Contains("HooshvareModelFamily.Other", selector);
    }

    [Fact]
    public void Agent_run_approval_outcomes_are_localized()
    {
        var source = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Agents/AgentRunApprovalAppService.cs");

        Assert.Contains("Hooshvare:AgentApprovalMissingPayload", source);
        Assert.Contains("Hooshvare:AgentApprovalToolNotFound", source);
        Assert.Contains("Hooshvare:AgentApprovalFailed", source);
        Assert.Contains("Hooshvare:AgentTurnFailed", source);
        Assert.DoesNotContain("missing tool payload", source);
        Assert.DoesNotContain("tool not found", source);
        Assert.DoesNotContain("exception.Message", source);
    }

    [Fact]
    public void Rag_project_load_errors_and_skip_reasons_are_localized()
    {
        var playground = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Hooshvare/HooshvarePlaygroundAppService.cs");
        var context = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Application/Hooshvare/HooshvarePlaygroundAppService.Context.cs");
        var editor = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvareEditorPage.razor.cs");
        var playgroundPage = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvarePlaygroundPage.razor");
        var playgroundCode = Read("modules/ai-hooshvare/src/SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor/Pages/AI/Hooshvare/HooshvarePlaygroundPage.razor.cs");

        Assert.Contains("Hooshvare:RagProjectsUnavailable", playground);
        Assert.DoesNotContain("code ?? exception.Message", playground);
        Assert.Contains("Hooshvare:CurrentPlaygroundSession", context);
        Assert.DoesNotContain("Current playground session", context);
        Assert.Contains("Hooshvare:CurrentDraftVersion", playground);
        Assert.DoesNotContain("Label = \"Current draft\"", playground);
        Assert.Contains("Hooshvare:CalendarKind:", playground);
        Assert.Contains("Hooshvare:AgentDefaultCalendar", playground);
        Assert.Contains("Hooshvare:HandoffMode:", playground);
        Assert.DoesNotContain("parts.Add(\"default\")", playground);
        Assert.Contains("Hooshvare:RagProjectsUnavailable", editor);
        Assert.DoesNotContain("_ragProjectsLoadError ??= \"Hooshvare:RagProjectsLoadFailed\"", editor);
        Assert.Contains("Hooshvare:RagProjectsLoadFailed", playgroundPage);
        Assert.Contains("Hooshvare:RagReason:RagProjectBindingRequired", playgroundCode);
        Assert.Contains("Hooshvare:RagReason:UnboundRagProject", playgroundCode);
        Assert.Contains("Hooshvare:RagReason:RagProjectSelectionRequired", playgroundCode);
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
