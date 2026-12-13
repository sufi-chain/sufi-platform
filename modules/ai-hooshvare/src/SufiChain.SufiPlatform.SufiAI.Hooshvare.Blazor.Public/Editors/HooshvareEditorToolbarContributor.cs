using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiBlazor.Contracts.Editors;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

public sealed class HooshvareEditorToolbarContributor : IEditorToolbarContributor
{
    public int Order => 90;

    public SbEditorSurface Surfaces =>
        SbEditorSurface.Toolbar | SbEditorSurface.BubbleMenu | SbEditorSurface.SlashMenu | SbEditorSurface.BlockMenu | SbEditorSurface.Code;

    public Task ConfigureAsync(EditorToolbarContext context)
    {
        if (HidesInlineAskAi(context.Scope))
        {
            return Task.CompletedTask;
        }

        var assistants = context.ServiceProvider.GetServices<IHooshvareEditorAssistant>().ToList();
        if (assistants.Count == 0)
        {
            return Task.CompletedTask;
        }

        context.Items.Add(new EditorToolbarItem
        {
            Id = "ask-ai",
            Group = "custom",
            Order = 40,
            IconName = "sparkles",
            LabelKey = "Editor:AskAi",
            Tooltip = "Ask AI",
            Surfaces = Surfaces,
            IsVisible = _ => true
        });

        return Task.CompletedTask;
    }

    private static bool HidesInlineAskAi(string? scope) =>
        string.Equals(scope, "kb-article", StringComparison.Ordinal) ||
        string.Equals(scope, "communication-template", StringComparison.Ordinal);
}
