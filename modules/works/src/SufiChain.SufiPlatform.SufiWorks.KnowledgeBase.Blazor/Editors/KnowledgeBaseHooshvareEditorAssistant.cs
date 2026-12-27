using Microsoft.Extensions.Localization;

using SufiChain.SufiBlazor.Contracts.Editors;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Localization;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Toolbars;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using Volo.Abp;

using Volo.Abp.Settings;



namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Editors;



public sealed class KnowledgeBaseHooshvareEditorAssistant : IHooshvareEditorAssistant

{

    private readonly IKBEditorAiModeratorAppService _appService;

    private readonly ArticleEditorToolbarActionService _toolbar;

    private readonly IStringLocalizer<KnowledgeBaseResource> _localizer;

    private readonly ISettingProvider _settingProvider;



    public KnowledgeBaseHooshvareEditorAssistant(

        IKBEditorAiModeratorAppService appService,

        ArticleEditorToolbarActionService toolbar,

        IStringLocalizer<KnowledgeBaseResource> localizer,

        ISettingProvider settingProvider)

    {

        _appService = appService;

        _toolbar = toolbar;

        _localizer = localizer;

        _settingProvider = settingProvider;

    }



    public string HooshvareKey => PlatformHooshvareKeys.HelpDeskKbArticleEditor;



    public Task<IReadOnlyList<HooshvareEditorPreset>> GetPresetsAsync(CancellationToken cancellationToken = default)

    {

        IReadOnlyList<HooshvareEditorPreset> presets =

        [

            new() { Id = "suggest", Label = _localizer["KnowledgeBase:HooshvarePresetSuggest"], Action = "suggest" },

            new() { Id = "rewrite", Label = _localizer["KnowledgeBase:HooshvarePresetRewrite"], Action = "rewrite" }

        ];

        return Task.FromResult(presets);

    }



    public async Task<HooshvareEditorResult> RunAsync(HooshvareEditorRequest request, CancellationToken cancellationToken = default)

    {

        if (!_toolbar.ArticleId.HasValue || !_toolbar.ProjectId.HasValue)

        {

            return new HooshvareEditorResult { Message = "Save the article before using AI." };

        }



        var selectedMarkdown = string.IsNullOrWhiteSpace(request.Selection)

            ? request.Document

            : request.Selection;

EditorAiMessageDto message;
        try
        {
            // HDK-08: a hung model call must end with a reason, not an endless "Working...".
            var timeout = ArticleEditorAiTurn.ResolveTimeout(
                await _settingProvider.GetOrNullAsync(ChatSettingNames.Ai.ResponseWaitSeconds));
            message = await ArticleEditorAiTurn.WaitAsync(
                _appService.SendMessageAsync(new SendEditorAiMessageInput

        {

            ProjectId = _toolbar.ProjectId.Value,

            ArticleId = _toolbar.ArticleId.Value,

            VersionId = _toolbar.VersionId,

            LanguageCode = _toolbar.LanguageCode,

            Action = EditorAiActionType.Suggest,

            Message = request.Prompt,

            ArticleTitle = _toolbar.Title,

            ArticleContent = request.Document,

            SelectedMarkdown = selectedMarkdown

                }),
                timeout);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A failed or timed-out turn returns a reason and never a replacement.
            return new HooshvareEditorResult { Message = DescribeFailure(exception) };
        }



        return new HooshvareEditorResult

        {

            ReplacementText = message.SuggestedMarkdown,

            OriginalText = message.OriginalMarkdown,

            RequiresDiffReview = message.RequiresDiffReview,

            ReplaceDocument = message.RequiresDiffReview,

            Message = message.Content

        };

    }



    private string DescribeFailure(Exception exception)
    {
        if (ArticleEditorAiTurn.IsTimeout(exception))
        {
            return _localizer["KnowledgeBase:AiReplyTimedOut"];
        }

        // A server refusal (feature off, assistant not bound, workspace missing) keeps its own text.
        if (exception is BusinessException business &&
            !string.IsNullOrWhiteSpace(business.Message) &&
            !string.Equals(business.Message, business.Code, StringComparison.Ordinal))
        {
            return business.Message;
        }

        return _localizer["KnowledgeBase:AiReplyFailed"];
    }

}

