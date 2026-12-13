using Microsoft.Extensions.Localization;

using SufiChain.SufiBlazor.Contracts.Editors;

using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;

using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Localization;

using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Toolbars;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Editors;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Editors;



public sealed class KnowledgeBaseHooshvareEditorAssistant : IHooshvareEditorAssistant

{

    private readonly IKBEditorAiModeratorAppService _appService;

    private readonly ArticleEditorToolbarActionService _toolbar;

    private readonly IStringLocalizer<KnowledgeBaseResource> _localizer;



    public KnowledgeBaseHooshvareEditorAssistant(

        IKBEditorAiModeratorAppService appService,

        ArticleEditorToolbarActionService toolbar,

        IStringLocalizer<KnowledgeBaseResource> localizer)

    {

        _appService = appService;

        _toolbar = toolbar;

        _localizer = localizer;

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

        var message = await _appService.SendMessageAsync(new SendEditorAiMessageInput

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

        });



        return new HooshvareEditorResult

        {

            ReplacementText = message.SuggestedMarkdown,

            OriginalText = message.OriginalMarkdown,

            RequiresDiffReview = message.RequiresDiffReview,

            ReplaceDocument = message.RequiresDiffReview,

            Message = message.Content

        };

    }

}

