using System;

using System.Collections.Generic;

using System.Linq;

using System.Text.RegularExpressions;

using System.Text.Json;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Components;

using Microsoft.AspNetCore.Components.Routing;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.Composer;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

using SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

using SufiChain.SufiPlatform.SufiCom.Permissions;

using SufiChain.SufiPlatform.SufiCom.Templates;

using SufiChain.SufiPlatform.SufiCom.Templates.AI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

using SufiChain.SufiPlatform.UI.Browser;

using SufiChain.SufiPlatform.UI.Layout;

using SufiChain.SufiBlazor.Components;

using SufiChain.SufiBlazor.Components.Forms;

using SufiChain.SufiBlazor.Contracts.Editors;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Microsoft.Extensions.Logging;



namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;



[Authorize(SufiComPermissions.Admin.Templates.Default)]

public partial class MessageTemplateEditor : SufiComComponentBase, IDisposable

{

    private static readonly Regex FencedCodePattern = new(

        "```(?:html|scriban|txt|text)?\\s*([\\s\\S]*?)```",

        RegexOptions.IgnoreCase | RegexOptions.Compiled);



    protected static class LoadingKeys

    {

        public const string Load = "load-template";

        public const string Save = "save-template";

        public const string Customize = "customize-template";

        public const string Preview = "preview-template";

        public const string Ai = "ai-template";

    }



    [Parameter] public Guid? TemplateId { get; set; }



    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject] protected IMessageTemplateAppService TemplateAppService { get; set; } = default!;

    [Inject] protected IMessageTemplateEditorAiAppService EditorAiAppService { get; set; } = default!;

    [Inject] protected MarkEditorToolbarActionService ToolbarActionService { get; set; } = default!;

    [Inject] protected ISessionStorageService SessionStorageService { get; set; } = default!;



    private MessageTemplateDto? _template;

    private string _templateKey = string.Empty;

    private string _culture = "en";

    private MessageChannel _channel = MessageChannel.SMS;

    private string? _description;

    private string _content = string.Empty;

    private SbCodeEditor? _codeEditor;

    private SbRichTextEditor? _richEditor;

    private string _loadedContent = string.Empty;

    private readonly MessageTemplateDraft _contentDraft = new();

    private string? _loadedDescription;

    private bool _isSystemTemplate;

    private TemplateContentFormat _contentFormat = TemplateContentFormat.PlainText;



    private List<TemplateVariableDto> _documentedVariables = new();

    private List<TemplateVariableDto> _editableVariables = new();

    private List<string> _undocumentedTokens = new();

    private Dictionary<string, string> _testData = new(StringComparer.OrdinalIgnoreCase);

    private RenderTemplateOutput? _previewResult;



    private bool _showPreviewDialog;

    private bool _showVariablesDialog;

    private bool _hooshvareStateLoaded;

    private string? _configuredWorkspaceName;

    private bool _aiAvailable;

    private string _hooshvareDisplayName = string.Empty;

    private bool _persistChatSession;

    private string _sessionContextSummary = string.Empty;

    private List<string> _shortcutPrompts = new();

    private readonly ChatMessengerState _hooshvareState = new();

    private readonly List<HooshvareChatMessageDto> _transientConversationHistory = new();

    private readonly Dictionary<Guid, ProposalReviewState> _proposalReviews = new();

    private Guid? _selectedHooshvareSessionId;

    private Guid? _activeProposalMessageId;

    private Guid? _hooshvareId;

    private Guid? _workspaceId;

    private bool _allowUserModelSelection;

    private bool _allowComposerEmoji = true;

    private bool _allowComposerAudio;

    private bool _allowComposerAttachment;

    private bool _allowComposerContext;

    private Guid? _modelConfigurationId;

    private bool _hooshvareRailPinned;

    private string? _hooshvareReplyPreview;

    private string _hooshvareContextKey = string.Empty;



    private bool _canEdit;

    private bool _canCreate;

    private bool _canUseAi;



    private Guid? _persistedTemplateId;

    private Guid? _loadedTemplateId;

    private bool _leavingAfterCreate;

    private bool _bodyEditorReady;

    private Guid? EffectiveTemplateId => TemplateId ?? _persistedTemplateId;

    private bool IsCreateMode => !EffectiveTemplateId.HasValue;

    // A successful create shares this component with the edit route. Until the route
    // changes, the unsaved-changes lock must not treat the saved body as dirty.
    private bool IsDirty =>

        !_leavingAfterCreate && (

        !string.Equals(_content, _loadedContent, StringComparison.Ordinal) ||

        !string.Equals(_description, _loadedDescription, StringComparison.Ordinal) ||

        HasVariableCatalogChanges());



    private bool CanSave =>

        !IsCreateMode

            ? _canEdit && !_isSystemTemplate

            : _canCreate;



    private bool ShowCustomizeButton => !IsCreateMode && _canEdit && _isSystemTemplate;

    private bool AllowVariableCatalogEdit => IsCreateMode || (!_isSystemTemplate && _canEdit);

    private bool ShowAiHooshvareTab => _canUseAi && !_isSystemTemplate;

    private bool ShowHooshvare => ShowAiHooshvareTab;

    private string EditorShellClass =>

        ShowHooshvare

            ? (_hooshvareRailPinned

                ? "template-editor-shell template-editor-shell--with-hooshvare template-editor-shell--rail-pinned"

                : "template-editor-shell template-editor-shell--with-hooshvare")

            : "template-editor-shell";

    private bool IsHtmlCodeEditor => _channel == MessageChannel.Email || _contentFormat == TemplateContentFormat.Html;

    private string TransientStorageKey => $"communication:template-hooshvare:{_templateKey}:{_culture}:{_channel}";



    protected override async Task OnInitializedAsync()

    {

        _bodyEditorReady = IsCreateMode;

        PageLayout.Title = IsCreateMode ? L["CreateTemplate"] : L["EditTemplate"];

        await SetPermissionsAsync();

        await LoadHooshvareStateAsync();

        await RefreshAiAvailabilityAsync();

        await EnsureHooshvareReadyAsync();

        SyncToolbarActionState();

        ToolbarActionService.VariablesRequested += OpenVariablesDialogAsync;

    }



    private async Task LoadHooshvareStateAsync()

    {

        if (!_canUseAi)

        {

            _configuredWorkspaceName = null;

            _hooshvareId = null;

            _workspaceId = null;

            _allowUserModelSelection = false;

            _allowComposerEmoji = true;

            _allowComposerAudio = false;

            _allowComposerAttachment = false;

            _allowComposerContext = false;

            return;

        }



        try

        {

            var state = await EditorAiAppService.GetHooshvareStateAsync();

            _hooshvareId = state.HooshvareId;

            _workspaceId = state.WorkspaceId;

            _configuredWorkspaceName = state.WorkspaceName;

            _hooshvareDisplayName = string.IsNullOrWhiteSpace(state.DisplayName) ? L["TemplateEditor:AiHooshvare"] : state.DisplayName;

            _persistChatSession = state.PersistChatSession;

            _allowUserModelSelection = state.AllowUserModelSelection;

            _allowComposerEmoji = state.AllowComposerEmoji;

            _allowComposerAudio = state.AllowComposerAudio;

            _allowComposerAttachment = state.AllowComposerAttachment;

            _allowComposerContext = state.AllowComposerContext;

            _shortcutPrompts = state.ShortcutPrompts;

            _hooshvareStateLoaded = true;

        }

        catch

        {

            _configuredWorkspaceName = null;

            _hooshvareDisplayName = L["TemplateEditor:AiHooshvare"];

            _shortcutPrompts = new List<string>();

            _hooshvareId = null;

            _workspaceId = null;

            _allowUserModelSelection = false;

            _allowComposerEmoji = true;

            _allowComposerAudio = false;

            _allowComposerAttachment = false;

            _allowComposerContext = false;

            _hooshvareStateLoaded = false;

        }

    }



    private async Task RefreshAiAvailabilityAsync()

    {

        if (!_canUseAi)

        {

            _aiAvailable = false;

            return;

        }



        try

        {

            _aiAvailable = await EditorAiAppService.IsAvailableAsync();

        }

        catch

        {

            _aiAvailable = false;

        }

    }



    protected override async Task OnParametersSetAsync()

    {

        if (TemplateId.HasValue && _loadedTemplateId != TemplateId)

        {

            _loadedTemplateId = TemplateId;

            _persistedTemplateId = TemplateId;

            PageLayout.Title = L["EditTemplate"];

            await LoadTemplateAsync(TemplateId.Value);

            _leavingAfterCreate = false;

        }

        else if (IsCreateMode)

        {

            await EnsureHooshvareReadyAsync();

        }



        SyncToolbarActionState();

    }



    private async Task SetPermissionsAsync()

    {

        _canEdit = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.Edit);

        _canCreate = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.Create);

        _canUseAi = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.UseAiHooshvare);

    }



    private async Task LoadTemplateAsync(Guid templateId)

    {

        await ExecuteWithLoadingAsync(async () =>

        {

            _template = await TemplateAppService.GetAsync(templateId);

            _templateKey = _template.TemplateKey;
            (PageLayout as IPageTrail).SetEntity(_templateKey);

            _culture = _template.Culture;

            _channel = _template.Channel;

            _description = _template.Description;

            _content = TemplateContentAnalyzer.NormalizeLegacySyntax(_template.Content);

            _contentDraft.Load(_content);

            _loadedContent = _contentDraft.Content;

            _loadedDescription = _description;

            _isSystemTemplate = _template.IsSystem;

            _editableVariables = _template.Variables.Select(CloneVariable).ToList();

            _contentFormat = TemplateContentAnalyzer.DetectFormat(_content, _channel);

            _bodyEditorReady = true;

            await LoadDocumentedVariablesAsync();

            UpdateUndocumentedTokens();

            BuildTestDataFromVariables();

            await RefreshAiAvailabilityAsync();

            await EnsureHooshvareReadyAsync();

            SyncToolbarActionState();

        }, LoadingKeys.Load);

    }



    private async Task OnTemplateKeyChangedAsync(string value)

    {

        _templateKey = value;

        if (IsCreateMode)

        {

            await LoadDocumentedVariablesAsync();

            BuildTestDataFromVariables();

            UpdateUndocumentedTokens();

            await EnsureHooshvareReadyAsync();

        }

    }



    private async Task LoadDocumentedVariablesAsync()

    {

        if (string.IsNullOrWhiteSpace(_templateKey))

        {

            _documentedVariables = new List<TemplateVariableDto>();

            return;

        }



        try

        {

            _documentedVariables = await TemplateAppService.GetAvailableVariablesAsync(_templateKey);

        }

        catch

        {

            _documentedVariables = new List<TemplateVariableDto>();

        }

    }



    private void BuildTestDataFromVariables()

    {

        var samples = _documentedVariables

            .Concat(_editableVariables)

            .Where(v => !string.IsNullOrWhiteSpace(v.Key))

            .Select(v => new TemplateVariableSample(v.Key, v.SampleValue, v.DefaultValue));



        var merged = TemplatePreviewDataBuilder.MergeSampleData(samples, _testData.ToDictionary(

            x => x.Key,

            x => (object)x.Value,

            StringComparer.OrdinalIgnoreCase));



        _testData = merged.ToDictionary(

            x => x.Key,

            x => x.Value?.ToString() ?? string.Empty,

            StringComparer.OrdinalIgnoreCase);

    }



    private void UpdateUndocumentedTokens()

    {

        var documentedKeys = _documentedVariables

            .Concat(_editableVariables)

            .Select(v => v.Key)

            .Concat(TemplateBuiltinVariables.All.Select(v => v.Key))

            .ToHashSet(StringComparer.OrdinalIgnoreCase);



        _undocumentedTokens = TemplateContentAnalyzer.ExtractScribanTokens(_content)

            .Where(token => !documentedKeys.Contains(token))

            .ToList();



        foreach (var token in _undocumentedTokens)

        {

            if (!_testData.ContainsKey(token))

            {

                _testData[token] = string.Empty;

            }

        }

    }



    private async Task OnContentChangedAsync(string? value)

    {

        _contentDraft.OnEditorValueChanged(value);

        _content = _contentDraft.Content;

        if (!_contentDraft.IsDirty)

        {

            _loadedContent = _content;

        }

        _contentFormat = TemplateContentAnalyzer.DetectFormat(_content, _channel);

        UpdateUndocumentedTokens();

        SyncToolbarActionState();

        await InvokeAsync(StateHasChanged);

    }



    private Task OnEditableVariablesChangedAsync(List<TemplateVariableDto> variables)

    {

        _editableVariables = variables;

        BuildTestDataFromVariables();

        UpdateUndocumentedTokens();

        return Task.CompletedTask;

    }



    private Task OnTestDataChangedAsync(Dictionary<string, string> testData)

    {

        _testData = testData;

        return Task.CompletedTask;

    }



    private async Task InsertVariableAsync(string key)

    {

        if (_isSystemTemplate)

        {

            return;

        }



        var token = $"{{{{ {key} }}}}";

        if (_codeEditor != null)

        {

            await _codeEditor.InsertTextAsync(token);

        }

        else if (_richEditor != null)

        {

            await _richEditor.InsertContentAsync(token, SbContentFormat.Markdown);

        }

        else

        {

            _content += token;

        }



        _contentFormat = TemplateContentAnalyzer.DetectFormat(_content, _channel);

        UpdateUndocumentedTokens();

        SyncToolbarActionState();

    }



    private async Task InsertVariableFromDialogAsync(string key)

    {

        await InsertVariableAsync(key);

        _showVariablesDialog = false;

    }



    private async Task SaveAsync()

    {

        var existingId = EffectiveTemplateId;

        if (existingId == null)

        {

            await ExecuteWithLoadingAsync(async () =>

            {

                var created = await TemplateAppService.CreateAsync(new CreateMessageTemplateDto

                {

                    TemplateKey = _templateKey,

                    Culture = _culture,

                    Channel = _channel,

                    Content = _content,

                    Description = _description,

                    Variables = _editableVariables.Where(v => !string.IsNullOrWhiteSpace(v.Key)).ToList()

                });



                _template = created;

                _persistedTemplateId = created.Id;

                _editableVariables = created.Variables.Select(CloneVariable).ToList();

                _contentDraft.MarkSaved();

                _loadedContent = _contentDraft.Content;

                _loadedDescription = _description;

                // V306: leave /create before the success toast. The lock treats a saved
                // create as clean, so the edit URL actually opens and the next save updates.

                _leavingAfterCreate = true;

                PageLayout.Title = L["EditTemplate"];

                NavigationManager.NavigateTo($"/panel/admin/communications/providers/templates/{created.Id:D}/edit");

                await Notify.SuccessAsync(L["Message:TemplateCreated"]);

            }, LoadingKeys.Save);



            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            _template = await TemplateAppService.UpdateAsync(existingId.Value, new UpdateMessageTemplateDto

            {

                Content = _content,

                Description = _description,

                Variables = _editableVariables.Where(v => !string.IsNullOrWhiteSpace(v.Key)).ToList()

            });



            _contentDraft.MarkSaved();

            _loadedContent = _contentDraft.Content;

            _loadedDescription = _description;

            await Notify.SuccessAsync(L["Message:TemplateUpdated"]);

        }, LoadingKeys.Save);

    }



    private async Task CustomizeAsync()

    {

        if (TemplateId == null)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            _template = await TemplateAppService.CustomizeAsync(TemplateId.Value);

            _isSystemTemplate = _template.IsSystem;

            _loadedContent = _content;

            await RefreshAiAvailabilityAsync();

            await Notify.SuccessAsync(L["Message:TemplateCustomized"]);

        }, LoadingKeys.Customize);

    }



    private async Task RefreshPreviewAsync()

    {

        if (string.IsNullOrWhiteSpace(_templateKey))

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var data = _testData.ToDictionary(x => x.Key, x => (object)x.Value, StringComparer.OrdinalIgnoreCase);

            _previewResult = await TemplateAppService.PreviewAsync(new RenderTemplateInput

            {

                TemplateKey = _templateKey,

                Culture = _culture,

                Channel = _channel,

                ContentOverride = _content,

                Data = data

            });



            if (_previewResult.ContentFormat == TemplateContentFormat.PlainText &&

                _channel != MessageChannel.Email)

            {

                _previewResult = new RenderTemplateOutput

                {

                    RenderedContent = _previewResult.RenderedContent,

                    TemplateKey = _previewResult.TemplateKey,

                    Culture = _previewResult.Culture,

                    CharacterCount = _previewResult.RenderedContent.Length,

                    HasMissingVariables = _previewResult.HasMissingVariables,

                    MissingVariables = _previewResult.MissingVariables,

                    ContentFormat = _previewResult.ContentFormat,

                    PlainTextPreview = _previewResult.PlainTextPreview,

                    SubjectPreview = _previewResult.SubjectPreview

                };

            }

        }, LoadingKeys.Preview);

    }



    private async Task OpenPreviewDialogAsync()

    {

        if (string.IsNullOrWhiteSpace(_templateKey))

        {

            await Message.WarnAsync(L["TemplateKeyHelp"]);

            return;

        }



        await RefreshPreviewAsync();

        _showPreviewDialog = true;

    }



    private Task OnPreviewDialogOpenChangedAsync(bool open)

    {

        _showPreviewDialog = open;

        return Task.CompletedTask;

    }



    private async Task SendHooshvareMessageAsync(ChatComposerSendRequest request)

    {

        if (!ShowAiHooshvareTab || !_aiAvailable)

        {

            return;

        }



        await ExecuteWithLoadingAsync(async () =>

        {

            var prompt = request.Body;

            var action = ResolveAiAction(prompt);

            var selection = await CaptureEditorSelectionAsync();

            var input = new TemplateEditorAiChatRequestDto

            {

                TemplateKey = _templateKey,

                Culture = _culture,

                Channel = _channel,

                Content = _content,

                Prompt = prompt,

                Action = action,

                Description = _description,

                Variables = _documentedVariables.Concat(_editableVariables).ToList(),

                SessionId = _persistChatSession ? _selectedHooshvareSessionId : null,

                PersistChatSession = _persistChatSession,

                ConversationHistory = _transientConversationHistory.ToList(),

                ModelConfigurationId = request.ModelConfigurationId ?? _modelConfigurationId,

                ReasoningEffort = request.ReasoningEffort

            };



            AddLocalMessage(prompt, ChatMessageSenderKind.Operator);

            _hooshvareReplyPreview = null;

            _hooshvareState.ClearDraft();

            _hooshvareState.IsWaitingForAiResponse = true;

            _hooshvareState.NotifyStateChanged();



            TemplateEditorAiAssistResultDto result;

            try

            {

                result = await EditorAiAppService.SendMessageAsync(input);

            }

            catch (Exception ex)

            {

                _hooshvareState.FailAiResponse(

                    L["TemplateEditor:AiReplyFailed"].Value,

                    _persistChatSession ? _selectedHooshvareSessionId : null);

                Logger.LogException(ex);

                return;

            }



            if (_persistChatSession && result.SessionId.HasValue)

            {

                _selectedHooshvareSessionId = result.SessionId;

                await LoadPersistedSessionAsync(result.SessionId.Value);

                RegisterLatestProposal(result);

            }

            else

            {

                var assistantMessageId = AddLocalMessage(BuildProposalMessageBody(result), ChatMessageSenderKind.Assistant);

                RegisterProposal(assistantMessageId, result);

                AddTransientHistory(prompt, result.AssistantMessage);

                await PersistTransientConversationAsync();

            }



            var appliedInline = await PresentDocumentSuggestionsAsync(result, selection);

            if (result.RequiresDiffReview && !appliedInline)

            {

                var proposalMessage = _hooshvareState.Messages.LastOrDefault(message => IsProposalMessage(message));

                if (proposalMessage != null)

                {

                    OpenProposalReview(proposalMessage);

                    _hooshvareRailPinned = true;

                }

            }



            if (!result.RequiresDiffReview && !string.IsNullOrWhiteSpace(result.SuggestedContent))

            {

                _content = result.SuggestedContent!;

                _contentFormat = TemplateContentAnalyzer.DetectFormat(_content, _channel);

                UpdateUndocumentedTokens();

                SyncToolbarActionState();

            }

            else if (!appliedInline && !result.RequiresDiffReview && !string.IsNullOrWhiteSpace(result.AssistantMessage))

            {

                _hooshvareReplyPreview = result.AssistantMessage;

            }



            UpdateSessionContextSummary(result.TotalTokens);

            _hooshvareState.IsWaitingForAiResponse = false;

            _hooshvareState.NotifyStateChanged();

        }, LoadingKeys.Ai);

    }



    private void OpenProposalReview(ChatMessageDto message)

    {

        _activeProposalMessageId = message.Id;

        _hooshvareState.NotifyStateChanged();

    }



    private async Task ApplyAiSuggestionAsync()

    {

        if (!_activeProposalMessageId.HasValue ||

            !_proposalReviews.TryGetValue(_activeProposalMessageId.Value, out var proposal))

        {

            return;

        }



        _content = proposal.SuggestedContent;

        _contentFormat = TemplateContentAnalyzer.DetectFormat(_content, _channel);

        UpdateUndocumentedTokens();

        SyncToolbarActionState();

        _activeProposalMessageId = null;

        await InvokeAsync(StateHasChanged);

    }



    private Task OnProposalSuggestedContentChangedAsync(string value)

    {

        if (_activeProposalMessageId.HasValue &&

            _proposalReviews.TryGetValue(_activeProposalMessageId.Value, out var proposal))

        {

            proposal.SuggestedContent = value;

        }



        return Task.CompletedTask;

    }



    private Dictionary<string, object> ResolveHooshvareMessageComponentParameters(ChatMessageDto message)

    {

        var proposal = _proposalReviews[message.Id];



        return new Dictionary<string, object>

        {

            [nameof(HooshvareTimelineDiffReviewMessage.ReviewTitle)] = L["TemplateEditor:DiffReview"].Value,

            [nameof(HooshvareTimelineDiffReviewMessage.StatusText)] = L["TemplateEditor:Proposal"].Value,

            [nameof(HooshvareTimelineDiffReviewMessage.SummaryText)] = string.Empty,

            [nameof(HooshvareTimelineDiffReviewMessage.ReviewNote)] = string.Empty,

            [nameof(HooshvareTimelineDiffReviewMessage.IsExpanded)] = _activeProposalMessageId == message.Id,

            [nameof(HooshvareTimelineDiffReviewMessage.OriginalContent)] = proposal.OriginalContent,

            [nameof(HooshvareTimelineDiffReviewMessage.SuggestedContent)] = proposal.SuggestedContent,

            [nameof(HooshvareTimelineDiffReviewMessage.SuggestedContentChanged)] = EventCallback.Factory.Create<string>(this, OnProposalSuggestedContentChangedAsync),

            [nameof(HooshvareTimelineDiffReviewMessage.Language)] = GetHooshvareDiffLanguage(),

            [nameof(HooshvareTimelineDiffReviewMessage.OpenReviewText)] = L["TemplateEditor:OpenDiffReview"].Value,

            [nameof(HooshvareTimelineDiffReviewMessage.ApplyText)] = L["TemplateEditor:ApplyChanges"].Value,

            [nameof(HooshvareTimelineDiffReviewMessage.DiscardText)] = L["TemplateEditor:DiscardProposal"].Value,

            [nameof(HooshvareTimelineDiffReviewMessage.OnOpenReview)] = EventCallback.Factory.Create(this, () => OpenProposalReview(message)),

            [nameof(HooshvareTimelineDiffReviewMessage.OnApply)] = EventCallback.Factory.Create(this, ApplyAiSuggestionAsync),

            [nameof(HooshvareTimelineDiffReviewMessage.OnDiscard)] = EventCallback.Factory.Create(this, DiscardAiSuggestionAsync)

        };

    }



    private Task DiscardAiSuggestionAsync()

    {

        _activeProposalMessageId = null;

        return Task.CompletedTask;

    }



    private Task HandleEditorShortcutAsync(string shortcut)

    {

        return shortcut switch

        {

            "save" when CanSave => SaveAsync(),

            "preview" => OpenPreviewDialogAsync(),

            _ => Task.CompletedTask

        };

    }



    private Task OpenVariablesDialogAsync()

    {

        _showVariablesDialog = true;

        return InvokeAsync(StateHasChanged);

    }



    private async Task EnsureHooshvareReadyAsync()

    {

        if (!ShowAiHooshvareTab)

        {

            return;

        }



        _hooshvareState.Messages ??= new List<ChatMessageDto>();



        if (!_hooshvareStateLoaded)

        {

            await LoadHooshvareStateAsync();

        }



        var contextKey = $"{_templateKey}:{_culture}:{_channel}:{_persistChatSession}";

        if (string.Equals(contextKey, _hooshvareContextKey, StringComparison.Ordinal))

        {

            return;

        }



        _hooshvareContextKey = contextKey;



        if (_persistChatSession)

        {

            await LoadPersistedSessionsAsync();

        }

        else

        {

            await RestoreTransientConversationAsync();

        }

    }



    private Task DismissHooshvareReplyPreviewAsync()

    {

        _hooshvareReplyPreview = null;

        return InvokeAsync(StateHasChanged);

    }



    private Task OpenHooshvareConversationAsync()

    {

        _hooshvareReplyPreview = null;

        _hooshvareRailPinned = true;

        return InvokeAsync(StateHasChanged);

    }



    private Task OnHooshvareRailPinnedChangedAsync(bool pinned)

    {

        _hooshvareRailPinned = pinned;

        return InvokeAsync(StateHasChanged);

    }



    private Task OnModelConfigurationIdChangedAsync(Guid? modelConfigurationId)

    {

        _modelConfigurationId = modelConfigurationId;

        return Task.CompletedTask;

    }



    private static bool HasEditorTextSelection(SbEditorSelection? selection)

    {

        return selection != null &&

               selection.From != selection.To &&

               !string.IsNullOrWhiteSpace(selection.Text);

    }



    private async Task<SbEditorSelection?> CaptureEditorSelectionAsync()

    {

        if (IsHtmlCodeEditor || _richEditor == null)

        {

            return null;

        }



        try

        {

            return await _richEditor.GetSelectionAsync();

        }

        catch (Exception ex)

        {

            Logger.LogDebug(ex, "Reading the template editor selection failed.");

            return null;

        }

    }



    private async Task<bool> PresentDocumentSuggestionsAsync(

        TemplateEditorAiAssistResultDto result,

        SbEditorSelection? selection)

    {

        if (IsHtmlCodeEditor ||

            _richEditor == null ||

            !result.RequiresDiffReview ||

            string.IsNullOrWhiteSpace(result.SuggestedContent))

        {

            return false;

        }



        var hasSelection = HasEditorTextSelection(selection);

        var suggestion = new SbEditorSuggestion

        {

            Id = Guid.NewGuid().ToString("N"),

            Kind = "replace",

            From = hasSelection ? selection!.From : 1,

            To = hasSelection ? selection!.To : 0,

            InsertText = result.SuggestedContent,

            DeleteText = hasSelection

                ? selection!.Text

                : result.OriginalContent ?? _content

        };



        await _richEditor.ShowSuggestionsAsync([suggestion]);

        return true;

    }



    private Task OnVariablesDialogOpenChangedAsync(bool open)

    {

        _showVariablesDialog = open;

        return Task.CompletedTask;

    }



    private async Task BackToListAsync()

    {

        if (IsDirty && !await Message.ConfirmAsync(L["TemplateEditor:DiscardUnsavedChanges"]))

        {

            return;

        }



        NavigationManager.NavigateTo("/panel/admin/communications/providers/templates");

    }



    private async Task ConfirmInternalNavigationAsync(LocationChangingContext context)

    {

        if (!IsDirty)

        {

            return;

        }



        if (!await Message.ConfirmAsync(L["TemplateEditor:DiscardUnsavedChanges"]))

        {

            context.PreventNavigation();

        }

    }



    private bool HasVariableCatalogChanges()

    {

        if (_template == null)

        {

            return _editableVariables.Any(v => !string.IsNullOrWhiteSpace(v.Key));

        }



        return !_editableVariables.SequenceEqual(_template.Variables, new TemplateVariableComparer());

    }



    private static TemplateVariableDto CloneVariable(TemplateVariableDto source) => new()

    {

        Key = source.Key,

        Description = source.Description,

        IsRequired = source.IsRequired,

        DefaultValue = source.DefaultValue,

        SampleValue = source.SampleValue

    };



    private static TemplateEditorAiAction ResolveAiAction(string prompt)

    {

        if (prompt.StartsWith("Translate:", StringComparison.OrdinalIgnoreCase))

        {

            return TemplateEditorAiAction.Translate;

        }



        if (prompt.StartsWith("ImproveHtml:", StringComparison.OrdinalIgnoreCase))

        {

            return TemplateEditorAiAction.ImproveHtml;

        }



        if (prompt.StartsWith("GenerateFromPrompt:", StringComparison.OrdinalIgnoreCase))

        {

            return TemplateEditorAiAction.GenerateFromPrompt;

        }



        return TemplateEditorAiAction.Rewrite;

    }



    private string GetFormatLabel() => _contentFormat switch

    {

        TemplateContentFormat.Html => L["TemplateEditor:FormatHtml"],

        TemplateContentFormat.Scriban => L["TemplateEditor:FormatScriban"],

        _ => L["TemplateEditor:FormatPlainText"]

    };



    private SbColor GetFormatBadgeColor() => _contentFormat switch

    {

        TemplateContentFormat.Html => SbColor.Info,

        TemplateContentFormat.Scriban => SbColor.Primary,

        _ => SbColor.Secondary

    };



    private SbCodeLanguage GetTemplateCodeLanguage() =>

        _contentFormat == TemplateContentFormat.Scriban

            ? SbCodeLanguage.Scriban

            : SbCodeLanguage.Html;



    private SbCodeLanguage GetHooshvareDiffLanguage() =>

        _contentFormat == TemplateContentFormat.Html

            ? SbCodeLanguage.Html

            : _contentFormat == TemplateContentFormat.Scriban

                ? SbCodeLanguage.Scriban

                : SbCodeLanguage.Markdown;



    private void SyncToolbarActionState()

    {

        ToolbarActionService.CanUseVariables = !_isSystemTemplate;

        ToolbarActionService.TemplateKey = _templateKey;

        ToolbarActionService.Culture = _culture;

        ToolbarActionService.Channel = _channel;

    }



    public void Dispose()

    {

        ToolbarActionService.VariablesRequested -= OpenVariablesDialogAsync;

        ToolbarActionService.ResetState();

    }



    private bool IsRtlCulture => IsRtlLanguage(_culture);

    private bool ShouldUseRtlEditor => IsRtlCulture && _channel != MessageChannel.Email;



    private static bool IsRtlLanguage(string? languageCode)

    {

        if (string.IsNullOrWhiteSpace(languageCode))

        {

            return false;

        }



        var normalized = languageCode.Split('-', StringSplitOptions.RemoveEmptyEntries)[0].ToLowerInvariant();

        return normalized is "ar" or "fa" or "he" or "ur";

    }



    private sealed class TemplateVariableComparer : IEqualityComparer<TemplateVariableDto>

    {

        public bool Equals(TemplateVariableDto? x, TemplateVariableDto? y)

        {

            if (x == null && y == null)

            {

                return true;

            }



            if (x == null || y == null)

            {

                return false;

            }



            return x.Key == y.Key &&

                   x.Description == y.Description &&

                   x.IsRequired == y.IsRequired &&

                   x.DefaultValue == y.DefaultValue &&

                   x.SampleValue == y.SampleValue;

        }



        public int GetHashCode(TemplateVariableDto obj) => HashCode.Combine(obj.Key, obj.Description, obj.IsRequired);

    }



    private Guid? GetComposerSessionId() => _persistChatSession ? _selectedHooshvareSessionId : null;



    private string GetConversationTitle()

    {

        if (_persistChatSession)

        {

            return _hooshvareState.SelectedSession?.Title ?? _hooshvareDisplayName;

        }



        return _hooshvareDisplayName;

    }



    private async Task ApplyHooshvareShortcutAsync(string shortcut)

    {

        _hooshvareState.DraftMessage = $"{shortcut}: ";

        _hooshvareState.NotifyStateChanged();

        await InvokeAsync(StateHasChanged);

    }



    private async Task LoadPersistedSessionsAsync()

    {

        if (string.IsNullOrWhiteSpace(_templateKey))

        {

            return;

        }



        _hooshvareState.IsLoadingSessions = true;

        _hooshvareState.NotifyStateChanged();



        var sessions = await EditorAiAppService.GetSessionsAsync(new TemplateEditorAiSessionListInput

        {

            TemplateKey = _templateKey,

            Culture = _culture,

            Channel = _channel

        });



        _hooshvareState.Sessions = sessions;

        _hooshvareState.IsLoadingSessions = false;



        if (_selectedHooshvareSessionId.HasValue && sessions.All(x => x.Id != _selectedHooshvareSessionId.Value))

        {

            _selectedHooshvareSessionId = null;

            _hooshvareState.SelectedSessionId = null;

            _hooshvareState.SelectedSession = null;

            _hooshvareState.Messages.Clear();

        }



        if (!_selectedHooshvareSessionId.HasValue && sessions.Count > 0)

        {

            _selectedHooshvareSessionId = sessions[0].Id;

            await LoadPersistedSessionAsync(sessions[0].Id);

        }

        else if (_selectedHooshvareSessionId.HasValue)

        {

            await LoadPersistedSessionAsync(_selectedHooshvareSessionId.Value);

        }



        UpdateSessionContextSummary();

        _hooshvareState.NotifyStateChanged();

    }



    private async Task SelectHooshvareSessionAsync(Guid? sessionId)

    {

        _selectedHooshvareSessionId = sessionId;

        if (sessionId.HasValue)

        {

            await LoadPersistedSessionAsync(sessionId.Value);

        }

        else

        {

            _hooshvareState.SelectedSessionId = null;

            _hooshvareState.SelectedSession = null;

            _hooshvareState.Messages.Clear();

            UpdateSessionContextSummary();

            _hooshvareState.NotifyStateChanged();

        }

    }



    private async Task LoadPersistedSessionAsync(Guid sessionId)

    {

        _hooshvareState.IsLoadingMessages = true;

        _hooshvareState.SelectedSessionId = sessionId;

        _hooshvareState.NotifyStateChanged();



        _hooshvareState.SelectedSession = await EditorAiAppService.GetSessionAsync(sessionId);

        var messages = await EditorAiAppService.GetMessagesAsync(sessionId);

        _hooshvareState.Messages = NormalizePersistedMessagesForDisplay(messages);

        _selectedHooshvareSessionId = sessionId;

        _activeProposalMessageId = null;

        _hooshvareState.IsLoadingMessages = false;

        UpdateSessionContextSummary();

        _hooshvareState.NotifyStateChanged();

    }



    private async Task StartNewHooshvareSessionAsync()

    {

        if (string.IsNullOrWhiteSpace(_templateKey))

        {

            return;

        }



        var session = await EditorAiAppService.CreateSessionAsync(new TemplateEditorAiSessionListInput

        {

            TemplateKey = _templateKey,

            Culture = _culture,

            Channel = _channel

        });



        var listItem = new ChatSessionListDto

        {

            Id = session.Id,

            Title = session.Title,

            AccessMode = session.AccessMode,

            ConversationKind = session.ConversationKind,

            ChannelOrigin = session.ChannelOrigin,

            Status = session.Status,

            AssistantWorkspaceId = session.AssistantWorkspaceId,

            AssistantWorkspaceName = session.AssistantWorkspaceName,

            AssistantId = session.AssistantId,

            IsExternallyOrchestrated = session.IsExternallyOrchestrated,

            LastMessageTime = session.LastMessageTime,

            ParticipantCount = session.Participants.Count

        };

        foreach (var extraProperty in session.ExtraProperties)

        {

            listItem.ExtraProperties[extraProperty.Key] = extraProperty.Value;

        }



        _hooshvareState.Sessions.Insert(0, listItem);



        await LoadPersistedSessionAsync(session.Id);

    }



    private async Task RestoreTransientConversationAsync()

    {

        if (_persistChatSession || string.IsNullOrWhiteSpace(_templateKey))

        {

            return;

        }



        var snapshot = await GetSessionStorageAsync<TransientHooshvareConversationState>(TransientStorageKey);

        _hooshvareState.Messages = snapshot?.Messages ?? new List<ChatMessageDto>();

        _hooshvareState.DraftMessage = snapshot?.DraftMessage ?? string.Empty;

        _transientConversationHistory.Clear();

        if (snapshot?.ConversationHistory != null)

        {

            _transientConversationHistory.AddRange(snapshot.ConversationHistory);

        }

        UpdateSessionContextSummary();

        _hooshvareState.NotifyStateChanged();

    }



    private Task PersistTransientConversationAsync()

    {

        if (_persistChatSession || string.IsNullOrWhiteSpace(_templateKey))

        {

            return Task.CompletedTask;

        }



        return SetSessionStorageAsync(TransientStorageKey, new TransientHooshvareConversationState

        {

            DraftMessage = _hooshvareState.DraftMessage,

            Messages = _hooshvareState.Messages,

            ConversationHistory = _transientConversationHistory

        }).AsTask();

    }



    private async Task<T?> GetSessionStorageAsync<T>(string key)

    {

        var json = await SessionStorageService.GetItemAsync(key);

        if (string.IsNullOrWhiteSpace(json))

        {

            return default;

        }



        try

        {

            return JsonSerializer.Deserialize<T>(json);

        }

        catch (JsonException)

        {

            return default;

        }

    }



    private ValueTask SetSessionStorageAsync<T>(string key, T value)

    {

        return SessionStorageService.SetItemAsync(key, JsonSerializer.Serialize(value));

    }



    private Guid AddLocalMessage(string body, ChatMessageSenderKind senderKind)

    {

        var messageId = Guid.NewGuid();

        _hooshvareState.Messages.Add(new ChatMessageDto

        {

            Id = messageId,

            SessionId = _selectedHooshvareSessionId ?? Guid.Empty,

            Body = body,

            SenderKind = senderKind,

            SenderUserId = senderKind == ChatMessageSenderKind.Operator ? CurrentUser.Id : null,

            CreationTime = DateTime.UtcNow

        });

        _hooshvareState.NotifyStateChanged();

        return messageId;

    }



    private void AddTransientHistory(string userPrompt, string assistantMessage)

    {

        _transientConversationHistory.Add(new HooshvareChatMessageDto

        {

            Role = "user",

            Content = BuildUserPromptPreview(userPrompt)

        });

        _transientConversationHistory.Add(new HooshvareChatMessageDto

        {

            Role = "assistant",

            Content = assistantMessage

        });

    }



    private string BuildUserPromptPreview(string prompt)

    {

        var dto = new TemplateEditorAiAssistInput

        {

            TemplateKey = _templateKey,

            Culture = _culture,

            Channel = _channel,

            Content = _content,

            Prompt = prompt,

            Action = ResolveAiAction(prompt),

            Description = _description,

            Variables = _documentedVariables.Concat(_editableVariables).ToList()

        };



        return JsonSerializer.Serialize(new

        {

            dto.TemplateKey,

            dto.Culture,

            Channel = dto.Channel.ToString(),

            dto.Prompt

        });

    }



    private void UpdateSessionContextSummary(int? totalTokens = null)

    {

        var messageCount = _hooshvareState.Messages.Count;

        if (_persistChatSession)

        {

            _sessionContextSummary = totalTokens.HasValue
                ? L["TemplateEditor:SessionContextWithTokens", messageCount, totalTokens.Value].Value
                : L["TemplateEditor:SessionContext", messageCount].Value;

            return;

        }



        _sessionContextSummary = L["TemplateEditor:TransientContext", messageCount].Value;

    }



    private bool IsProposalMessage(ChatMessageDto message)

    {

        return message.SenderKind == ChatMessageSenderKind.Assistant &&

               _proposalReviews.ContainsKey(message.Id);

    }



    private Type? ResolveHooshvareMessageComponentType(ChatMessageDto message) =>

        IsProposalMessage(message)

            ? typeof(HooshvareTimelineDiffReviewMessage)

            : null;



    private bool ShouldHideDefaultHooshvareMessageBody(ChatMessageDto message) =>

        IsProposalMessage(message);



    private bool IsFullWidthHooshvareMessage(ChatMessageDto message) =>

        IsProposalMessage(message) && _activeProposalMessageId == message.Id;



    private void RegisterLatestProposal(TemplateEditorAiAssistResultDto result)

    {

        if (!result.RequiresDiffReview || string.IsNullOrWhiteSpace(result.SuggestedContent))

        {

            return;

        }



        var assistantMessage = _hooshvareState.Messages

            .LastOrDefault(message => message.SenderKind == ChatMessageSenderKind.Assistant);



        if (assistantMessage == null)

        {

            return;

        }



        RegisterProposal(assistantMessage.Id, result);

    }



    private void RegisterProposal(Guid messageId, TemplateEditorAiAssistResultDto result)

    {

        if (!result.RequiresDiffReview || string.IsNullOrWhiteSpace(result.SuggestedContent))

        {

            return;

        }



        _proposalReviews[messageId] = new ProposalReviewState

        {

            OriginalContent = result.OriginalContent ?? _content,

            SuggestedContent = result.SuggestedContent

        };

    }



    private string BuildProposalMessageBody(TemplateEditorAiAssistResultDto result)

    {

        return result.AssistantMessage;

    }



    private List<ChatMessageDto> NormalizePersistedMessagesForDisplay(List<ChatMessageDto> messages)

    {

        _proposalReviews.Clear();



        var normalized = new List<ChatMessageDto>();

        var assistantBuffer = new List<ChatMessageDto>();



        void FlushAssistantBuffer()

        {

            if (assistantBuffer.Count == 0)

            {

                return;

            }



            var selectedAssistant = assistantBuffer[^1];

            RegisterProposalFromPersistedMessage(selectedAssistant);

            normalized.Add(selectedAssistant);

            assistantBuffer.Clear();

        }



        foreach (var message in messages.OrderBy(x => x.CreationTime))

        {

            if (message.SenderKind == ChatMessageSenderKind.Operator)

            {

                FlushAssistantBuffer();

                message.Body = NormalizeOperatorDisplayBody(message.Body);

                normalized.Add(message);

                continue;

            }



            if (message.SenderKind == ChatMessageSenderKind.Assistant)

            {

                assistantBuffer.Add(message);

                continue;

            }



            FlushAssistantBuffer();

            normalized.Add(message);

        }



        FlushAssistantBuffer();

        return normalized;

    }



    private void RegisterProposalFromPersistedMessage(ChatMessageDto message)

    {

        var suggestedContent = ExtractSuggestedContent(message.Body);

        if (string.IsNullOrWhiteSpace(suggestedContent))

        {

            return;

        }



        _proposalReviews[message.Id] = new ProposalReviewState

        {

            OriginalContent = _content,

            SuggestedContent = suggestedContent

        };

    }



    private static string NormalizeOperatorDisplayBody(string body)

    {

        if (string.IsNullOrWhiteSpace(body))

        {

            return string.Empty;

        }



        const string marker = "User prompt:";

        var markerIndex = body.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (markerIndex < 0)

        {

            return body.Trim();

        }



        var prompt = body[(markerIndex + marker.Length)..]

            .Split('\n', StringSplitOptions.RemoveEmptyEntries)[0]

            .Trim();



        return prompt.EndsWith(':')

            ? prompt[..^1].TrimEnd()

            : prompt;

    }



    private static string? ExtractSuggestedContent(string assistantMessage)

    {

        var match = FencedCodePattern.Match(assistantMessage);

        if (match.Success)

        {

            return match.Groups[1].Value.Trim();

        }



        return null;

    }



    private sealed class ProposalReviewState

    {

        public string OriginalContent { get; set; } = string.Empty;



        public string SuggestedContent { get; set; } = string.Empty;

    }



    private sealed class TransientHooshvareConversationState

    {

        public string DraftMessage { get; set; } = string.Empty;

        public List<ChatMessageDto> Messages { get; set; } = new();

        public List<HooshvareChatMessageDto> ConversationHistory { get; set; } = new();

    }

}

