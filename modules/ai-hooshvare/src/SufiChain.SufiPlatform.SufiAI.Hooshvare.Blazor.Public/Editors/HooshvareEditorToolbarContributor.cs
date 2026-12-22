using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;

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

        var localizer = context.ServiceProvider.GetRequiredService<IStringLocalizer<AIHooshvareResource>>();
        context.Items.Add(new EditorToolbarItem
        {
            Id = "ask-ai",
            Group = "custom",
            Order = 40,
            IconName = "sparkles",
            Label = localizer["Hooshvare:AskAi"],
            Tooltip = localizer["Hooshvare:AskAi"],
            Surfaces = Surfaces,
            IsVisible = _ => true
        });

        return Task.CompletedTask;
    }

    private static bool HidesInlineAskAi(string? scope) =>
        string.Equals(scope, "kb-article", StringComparison.Ordinal) ||
        string.Equals(scope, "communication-template", StringComparison.Ordinal);
}
