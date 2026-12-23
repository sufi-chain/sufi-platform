using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Templates.AI;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Editors;

public sealed class TemplateHooshvareEditorAssistant : IHooshvareEditorAssistant
{
    private readonly IMessageTemplateEditorAiAppService _appService;
    private readonly MarkEditorToolbarActionService _toolbar;
    private readonly IStringLocalizer<SufiComResource> _localizer;

    public TemplateHooshvareEditorAssistant(
        IMessageTemplateEditorAiAppService appService,
        MarkEditorToolbarActionService toolbar,
        IStringLocalizer<SufiComResource> localizer)
    {
        _appService = appService;
        _toolbar = toolbar;
        _localizer = localizer;
    }

    public string HooshvareKey => PlatformHooshvareKeys.SufiComTemplateEditor;

    public Task<IReadOnlyList<HooshvareEditorPreset>> GetPresetsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<HooshvareEditorPreset> presets =
        [
            new() { Id = "rewrite", Label = _localizer["TemplateEditor:Rewrite"], Action = "rewrite" }
        ];

        return Task.FromResult(presets);
    }

    public async Task<HooshvareEditorResult> RunAsync(HooshvareEditorRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_toolbar.TemplateKey))
        {
            return new HooshvareEditorResult { Message = _localizer["TemplateEditor:SaveBeforeAi"] };
        }

        var result = await _appService.AssistAsync(new TemplateEditorAiAssistInput
        {
            TemplateKey = _toolbar.TemplateKey,
            Culture = _toolbar.Culture,
            Channel = _toolbar.Channel,
            Content = request.Document,
            Prompt = request.Prompt,
            Action = TemplateEditorAiAction.Rewrite
        });

        return new HooshvareEditorResult
        {
            ReplacementText = result.SuggestedContent,
            OriginalText = result.OriginalContent,
            RequiresDiffReview = result.RequiresDiffReview,
            ReplaceDocument = result.RequiresDiffReview,
            Message = result.AssistantMessage
        };
    }
}
