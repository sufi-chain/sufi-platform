using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiBlazor.Contracts.Editors;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

public sealed class HooshvareSbEditorAiBridge : ISbEditorAiAssistant
{
    private readonly IServiceProvider _serviceProvider;

    public HooshvareSbEditorAiBridge(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<SbEditorAiResult> AssistAsync(SbEditorAiRequest request, CancellationToken cancellationToken = default)
    {
        var assistants = _serviceProvider.GetServices<IHooshvareEditorAssistant>().ToList();
        var assistant = assistants.FirstOrDefault(a =>
                            string.Equals(a.HooshvareKey, request.HooshvareKey, StringComparison.Ordinal))
                        ?? (assistants.Count == 1 ? assistants[0] : null);

        if (assistant == null)
        {
            var localizer = _serviceProvider.GetRequiredService<IStringLocalizer<AIHooshvareResource>>();
            return new SbEditorAiResult { Message = localizer["Hooshvare:AiNotConfigured"] };
        }

        var result = await assistant.RunAsync(new HooshvareEditorRequest
        {
            HooshvareKey = assistant.HooshvareKey,
            Action = "suggest",
            Prompt = request.Prompt,
            Document = request.Document,
            Selection = request.Selection,
            ContentFormat = request.ContentFormat,
            Culture = request.Culture
        }, cancellationToken);

        return new SbEditorAiResult
        {
            ReplacementText = result.ReplacementText,
            ReplaceDocument = result.ReplaceDocument,
            RequiresDiffReview = result.RequiresDiffReview,
            OriginalText = result.OriginalText,
            Message = result.Message,
            Suggestions = result.Suggestions
        };
    }
}
