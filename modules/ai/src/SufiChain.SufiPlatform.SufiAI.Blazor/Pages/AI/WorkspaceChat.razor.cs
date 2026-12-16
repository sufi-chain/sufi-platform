using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Blazor;
using SufiChain.SufiPlatform.SufiAI.Blazor.Components;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.UI.Browser;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;

public partial class WorkspaceChat : AIComponentBase
{
    private readonly ChatMessengerState _messengerState = new();
    private List<WorkspaceDto> _workspaces = new();
    private Guid? _workspaceId;
    private string _workspaceName = string.Empty;
    private bool _loadingWorkspaces = true;

    private string? _turnFailureNotice;
    private bool _workspacesLoadStarted;
    private bool _savedMode = true;
    private bool _sending;
    private int _sendGeneration;
    private bool _replyCancelledByUser;
    private CancellationTokenSource? _turnCancellation;
    private bool _hasTranscriptionRoute;
    private Guid? _modelConfigurationId;
    private string? _reasoningEffort;
    private OpenAIApiMode _apiMode = OpenAIApiMode.ChatCompletions;
    private AIModelRouteDto? _selectedRoute;
    private ChatComposerCapabilitiesDto? _capabilities;
    private string _anonymousDraft = string.Empty;
    private List<ChatMessageDto> _anonymousMessages = new();

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    [Inject] protected ISufiAIChatAppService ChatAppService { get; set; } = default!;

    [Inject] protected IAIAppService ModelAppService { get; set; } = default!;

    [Inject] protected IChatSessionAppService SessionAppService { get; set; } = default!;

    [Inject] protected IChatMessageAppService MessageAppService { get; set; } = default!;

    [Inject] protected IChatAssistantTranscriptWriter AssistantTranscripts { get; set; } = default!;

    private readonly AssistantTranscriptAttempt _assistantSave = new();
    private FailedAssistantSave? _failedAssistantSave;
    private int _assistantAttemptGeneration;

    [Inject] protected IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService { get; set; } = default!;

    [Inject] protected ISessionStorageService SessionStorage { get; set; } = default!;

    private IFileStorageIntegrationService? _fileStorage;
    private bool _fileStorageResolved;

    [Inject] protected IWorkspaceAppService Workspaces { get; set; } = default!;

    protected ChatMessengerState MessengerState => _messengerState;

    private decimal _contextPercent => ContextBudget.Percent(
        MessengerState.Messages.Sum(item => (item.Body?.Length ?? 0) / 4),
        200_000);

    protected bool HasSelectedSession => _savedMode && MessengerState.SelectedSessionId.HasValue;

    protected bool CanStartSavedChat => _savedMode && HasSelectedSession;

    protected bool AcceptsImage => _selectedRoute?.AcceptsImageInput == true;

    protected bool AcceptsFile => _selectedRoute?.AcceptsFileInput == true;

    protected bool HideVoice => ComposerVoiceVisibility.HideVoice(_savedMode);

    protected string? VoiceUnavailableHint =>
        ComposerVoiceVisibility.UnavailableReasonKey(_hasTranscriptionRoute, HasSelectedSession);

    protected bool HideAttachments => !_savedMode || (!AcceptsImage && !AcceptsFile) || !HasSelectedSession;

    protected RenderFragment ModelToolbar => builder =>
    {
        if (_workspaceId is not Guid workspaceId)
        {
            return;
        }

        builder.OpenComponent<WorkspaceModelSelector>(0);
        builder.AddAttribute(1, "WorkspaceId", workspaceId);
        builder.AddAttribute(2, "Compact", true);
        builder.AddAttribute(3, "Disabled", _sending);
        builder.AddAttribute(4, "ModelConfigurationId", _modelConfigurationId);
        builder.AddAttribute(5, "ModelConfigurationIdChanged", EventCallback.Factory.Create<Guid?>(this, OnModelChangedAsync));
        builder.AddAttribute(6, "ReasoningEffort", _reasoningEffort);
        builder.AddAttribute(7, "ReasoningEffortChanged", EventCallback.Factory.Create<string?>(this, OnEffortChangedAsync));
        builder.AddAttribute(8, "ApiMode", _apiMode);
        builder.AddAttribute(9, "ApiModeChanged", EventCallback.Factory.Create<OpenAIApiMode>(this, OnApiModeChangedAsync));
        builder.AddAttribute(10, "RouteChanged", EventCallback.Factory.Create<AIModelRouteDto?>(this, OnRouteChangedAsync));
        builder.CloseComponent();
    };

    protected override void OnInitialized()
    {
        MessengerState.StateChanged += OnMessengerStateChanged;
        PageLayout.Title = L["WorkspaceChat"];
    }

    protected override void Dispose(bool disposing)
    {
        MessengerState.StateChanged -= OnMessengerStateChanged;
        base.Dispose(disposing);
    }

    private void OnMessengerStateChanged()
    {
        if (IsDisposed)
        {
            return;
        }

        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender || _workspacesLoadStarted || !IsInteractive)
        {
            return;
        }

        _workspacesLoadStarted = true;
        await LoadWorkspacesAsync();
    }

    private async Task LoadWorkspacesAsync()
    {
        _loadingWorkspaces = true;
        try
        {
            var result = await Workspaces.GetLookupAsync();
            _workspaces = result.Where(workspace => workspace.IsActive).ToList();
        }
        finally
        {
            _loadingWorkspaces = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task OnWorkspaceChangedAsync(Guid? workspaceId)
    {
        _workspaceId = workspaceId;
        var workspace = _workspaces.FirstOrDefault(item => item.Id == workspaceId);
        _workspaceName = workspace?.Name ?? string.Empty;
        _selectedRoute = null;
        _modelConfigurationId = null;
        _reasoningEffort = null;
        _apiMode = OpenAIApiMode.ChatCompletions;
        _hasTranscriptionRoute = false;
        MessengerState.Sessions = new List<ChatSessionListDto>();
        MessengerState.ClearMessages();
        MessengerState.SelectedSessionId = null;
        MessengerState.SelectedSession = null;
        AbandonAssistantTurn();
        _anonymousMessages = new List<ChatMessageDto>();
        _anonymousDraft = string.Empty;
        if (workspaceId is not Guid id)
        {
            return;
        }

        _savedMode = await ReadSavedModeAsync(id);
        await LoadTranscriptionAvailabilityAsync(id);
        await LoadSavedSessionsAsync();
        if (!_savedMode)
        {
            await LoadAnonymousTranscriptAsync(id);
        }

        await RefreshCapabilitiesAsync();
    }

    private async Task SetModeAsync(bool saved)
    {
        if (_savedMode == saved || _workspaceId is not Guid workspaceId)
        {
            return;
        }

        _savedMode = saved;
        await SessionStorage.SetItemAsync(ModeKey(workspaceId), saved ? "saved" : "anonymous");
        MessengerState.ClearMessages();
        MessengerState.SelectedSessionId = null;
        MessengerState.SelectedSession = null;
        AbandonAssistantTurn();
        if (saved)
        {
            await LoadSavedSessionsAsync();
        }
        else
        {
            await LoadAnonymousTranscriptAsync(workspaceId);
        }

        await RefreshCapabilitiesAsync();
    }

    private Task StartNewSavedChatAsync()
    {
        MessengerState.ClearMessages();
        MessengerState.SelectedSessionId = null;
        MessengerState.SelectedSession = null;
        AbandonAssistantTurn();
        MessengerState.DraftMessage = string.Empty;
        return Task.CompletedTask;
    }

    private async Task OnSessionSelectedAsync(Guid sessionId)
    {
        BindSelectedSession(sessionId);
        if (!_savedMode)
        {
            await SetModeAsync(true);
        }

        var session = await SessionAppService.GetAsync(sessionId);
        MessengerState.SelectedSession = session;
        MessengerState.SelectedSessionId = session.Id;
        var messages = await MessageAppService.GetListAsync(new GetChatMessageListInput
        {
            SessionId = sessionId,
            MaxResultCount = 100
        });
        MessengerState.ReplaceMessages(messages.Items);
        await RefreshCapabilitiesAsync();
    }

    private Task OnModelChangedAsync(Guid? modelConfigurationId)
    {
        _modelConfigurationId = modelConfigurationId;
        return Task.CompletedTask;
    }

    private Task OnEffortChangedAsync(string? effort)
    {
        _reasoningEffort = effort;
        return Task.CompletedTask;
    }

    private Task OnApiModeChangedAsync(OpenAIApiMode mode)
    {
        _apiMode = mode;
        return Task.CompletedTask;
    }

    private async Task OnRouteChangedAsync(AIModelRouteDto? route)
    {
        _selectedRoute = route;
        _modelConfigurationId = route is { IsUserSelectable: true } ? route.Id : null;

        await RefreshCapabilitiesAsync();
    }

    private Task OnAnonymousDraftChangedAsync(string draft)
    {
        _anonymousDraft = draft;
        return Task.CompletedTask;
    }

    private Task OnSavedDraftChangedAsync(string draft)
    {
        MessengerState.DraftMessage = draft;
        return Task.CompletedTask;
    }

    private async Task OnSendAsync(ChatComposerSendRequest request)
    {
        if (_sending || _workspaceId == null || string.IsNullOrWhiteSpace(_workspaceName) || string.IsNullOrWhiteSpace(request.Body))
        {
            return;
        }

        if (ContextBudget.BlocksSend(ContextBudget.State(_contextPercent)))
        {
            await Message.WarnAsync(L["WorkspaceChat:ContextHardStop"]);
            return;
        }

        if (_selectedRoute is not { IsReady: true })
        {
            await Message.ErrorAsync(L["WorkspaceChat:NoSelectableChatRoutes"]);
            return;
        }

        var generation = ++_sendGeneration;
        _sending = true;
        _replyCancelledByUser = false;
        AbandonAssistantTurn();
        MessengerState.IsSendingMessage = true;
        _ = ReleaseSendAfterWaitAsync(generation);
        try
        {
            if (_savedMode)
            {
                await SendSavedAsync(request);
            }
            else
            {
                await SendAnonymousAsync(request.Body.Trim());
            }
        }
        catch (Exception exception)
        {
            MessengerState.IsWaitingForAiResponse = false;
            if (!IsDisposed)
            {
                await HandleErrorAsync(exception);
            }
        }
        finally
        {
            if (generation == _sendGeneration)
            {
                _sending = false;
                MessengerState.IsSendingMessage = false;
                MessengerState.IsWaitingForAiResponse = false;
                MessengerState.NotifyStateChanged();
            }
        }
    }

    /// <summary>
    /// A reply that never arrives used to leave Send disabled for the whole HTTP call.
    /// After the messenger wait, Send is usable again. A later reply can still be stored.
    /// </summary>
    private async Task ReleaseSendAfterWaitAsync(int generation)
    {
        try
        {
            await Task.Delay(ChatAiResponseWait.Resolve(null), ComponentCancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (IsDisposed || generation != _sendGeneration || !_sending)
        {
            return;
        }

        _sending = false;
        MessengerState.ReleaseAfterMissedReply();
        await InvokeAsync(StateHasChanged);
    }

    private async Task SendSavedAsync(ChatComposerSendRequest request)
    {
        var body = request.Body.Trim();
        var created = false;
        if (!MessengerState.SelectedSessionId.HasValue)
        {
            var session = await SessionAppService.CreateAsync(new CreateChatSessionInput
            {
                Title = BuildTitle(body),
                AccessMode = AccessMode.PublicAuthenticated,
                ConversationKind = ConversationKind.Assistant,
                ChannelOrigin = ChannelOrigin.Web,
                AssistantWorkspaceId = _workspaceId,
                AssistantWorkspaceName = _workspaceName,
                ExternalOrchestration = true,
                Origin = ChatSessionOrigin.WorkspaceChat,
                Participants = CurrentUser.Id is Guid userId
                    ? new List<AddChatParticipantInput>
                    {
                        new()
                        {
                            UserId = userId,
                            ParticipantKind = ChatMessageSenderKind.Visitor
                        }
                    }
                    : new List<AddChatParticipantInput>()
            });
            MessengerState.SelectedSession = session;
            MessengerState.Sessions.Insert(0, ToListItem(session));
            MessengerState.SelectSession(session.Id);
            created = true;
        }

        var sessionId = MessengerState.SelectedSessionId!.Value;
        var userMessage = await MessageAppService.SendAsync(new SendChatMessageInput
        {
            SessionId = sessionId,
            Body = body,
            SenderKind = ChatMessageSenderKind.Visitor,
            AttachmentFileIds = request.AttachmentFileIds,
            ModelConfigurationId = _modelConfigurationId,
            ReasoningEffort = _reasoningEffort
        });
        MessengerState.AddMessageIfMissing(userMessage);
        MessengerState.DraftMessage = string.Empty;
        MessengerState.DraftAttachmentFileIds = new List<Guid>();
        if (created)
        {
            await SessionAppService.UpdateMySessionTitleAsync(sessionId, new UpdateChatSessionTitleInput
            {
                Title = BuildTitle(body)
            });
        }

        var history = MessengerState.Messages
            .Where(message => message.Id != userMessage.Id)
            .Select(message => new SufiAIChatMessageDto
            {
                Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                Content = message.Body
            })
            .ToList();
        var attachments = await BuildAttachmentsAsync(request.AttachmentFileIds);
        var preview = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            SenderKind = ChatMessageSenderKind.Assistant,
            CreationTime = DateTime.UtcNow
        };
        MessengerState.IsWaitingForAiResponse = true;
        MessengerState.NotifyStateChanged();
        var replyText = await ReadChatReplyAsync(new SufiAISendChatMessageInput
        {
            WorkspaceName = _workspaceName,
            ModelConfigurationId = _modelConfigurationId,
            Message = body,
            ReasoningEffort = _reasoningEffort,
            OpenAIApiMode = _apiMode,
            Attachments = attachments,
            ConversationHistory = history
        }, sessionId, text =>
        {
            preview.Body = text;
            MessengerState.IsWaitingForAiResponse = false;
            MessengerState.AddMessageIfMissing(preview);
            MessengerState.NotifyStateChanged();
            return Task.CompletedTask;
        });

        MessengerState.IsWaitingForAiResponse = false;
        if (replyText.Length == 0)
        {
            if (!_replyCancelledByUser)
            {
                preview.Body = TurnFailureText();
                MessengerState.AddMessageIfMissing(preview);
            }

            MessengerState.NotifyStateChanged();
            return;
        }

        var stored = await SaveAssistantReplyAsync(sessionId, userMessage.Id, replyText);
        if (stored.Count > 0)
        {
            MessengerState.Messages.RemoveAll(message => message.Id == preview.Id);
        }

        MessengerState.NotifyStateChanged();
        await LoadSavedSessionsAsync();
    }

    /// <summary>
    /// sufi-chain#551: the chat body column is 16000 characters. The server stores a longer reply
    /// as ordered parts in one transaction, and a reload shows every part including boundary spaces.
    /// </summary>
    private Task<IReadOnlyList<ChatMessageDto>> SaveAssistantReplyAsync(Guid sessionId, Guid userTurnId, string reply)
    {
        return SaveAssistantTurnAsync(sessionId, userTurnId, reply, retry: false);
    }

    internal Guid OperationIdForSave(Guid sessionId, Guid userTurnId, string reply)
    {
        _ = reply;
        return _assistantSave.BeginTurn(sessionId, userTurnId);
    }

    internal Guid OperationIdForRetry(Guid sessionId, Guid userTurnId)
    {
        return _assistantSave.RetryFailedTurn(sessionId, userTurnId);
    }

    internal void MarkAssistantDeliveryFailed()
    {
        _assistantSave.NoteFailure();
    }

    internal void MarkAssistantDeliveryStored()
    {
        _assistantSave.Complete();
    }

    internal void BindSelectedSession(Guid sessionId)
    {
        if (MessengerState.SelectedSessionId != sessionId)
        {
            AbandonAssistantAttempt();
        }

        if (_failedAssistantSave is not null && _failedAssistantSave.SessionId != sessionId)
        {
            _failedAssistantSave = null;
        }

        _assistantSave.LeaveSession(sessionId);
    }

    internal void AbandonAssistantTurn()
    {
        _failedAssistantSave = null;
        _assistantSave.LeaveSession(Guid.Empty);
        AbandonAssistantAttempt();
    }

    private void AbandonAssistantAttempt()
    {
        _assistantAttemptGeneration++;
    }

    private bool IsCurrentAssistantAttempt(int generation, Guid sessionId)
    {
        return generation == _assistantAttemptGeneration
            && MessengerState.SelectedSessionId == sessionId;
    }

    private async Task RetryFailedAssistantSaveFromUiAsync()
    {
        if (_failedAssistantSave is not { } failed || _sending)
        {
            return;
        }

        var generation = ++_sendGeneration;
        _sending = true;
        MessengerState.IsSendingMessage = true;
        try
        {
            await SaveAssistantTurnAsync(failed.SessionId, failed.UserTurnId, failed.Reply, retry: true);
            await LoadSavedSessionsAsync();
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                await HandleErrorAsync(exception);
            }
        }
        finally
        {
            if (generation == _sendGeneration)
            {
                _sending = false;
                MessengerState.IsSendingMessage = false;
                MessengerState.NotifyStateChanged();
            }
        }
    }

    private async Task<IReadOnlyList<ChatMessageDto>> SaveAssistantTurnAsync(
        Guid sessionId,
        Guid userTurnId,
        string reply,
        bool retry)
    {
        var generation = _assistantAttemptGeneration;
        var operationId = retry
            ? OperationIdForRetry(sessionId, userTurnId)
            : OperationIdForSave(sessionId, userTurnId, reply);
        try
        {
            var stored = await AssistantTranscripts.SaveForCurrentUserAsync(new SendAssistantTranscriptInput
            {
                SessionId = sessionId,
                Body = reply,
                ModelConfigurationId = _modelConfigurationId,
                ReasoningEffort = _reasoningEffort,
                OperationId = operationId
            });
            if (!IsCurrentAssistantAttempt(generation, sessionId))
            {
                return stored;
            }

            _failedAssistantSave = null;
            MarkAssistantDeliveryStored();
            foreach (var assistantMessage in stored)
            {
                MessengerState.AddMessageIfMissing(assistantMessage);
            }

            return stored;
        }
        catch
        {
            if (IsCurrentAssistantAttempt(generation, sessionId))
            {
                _failedAssistantSave = new FailedAssistantSave(sessionId, userTurnId, reply);
                MarkAssistantDeliveryFailed();
            }

            throw;
        }
    }

    private sealed record FailedAssistantSave(Guid SessionId, Guid UserTurnId, string Reply);

    private async Task SendAnonymousAsync(string body)
    {
        var history = _anonymousMessages
            .Select(message => new SufiAIChatMessageDto
            {
                Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",
                Content = message.Body
            })
            .ToList();
        _anonymousMessages.Add(new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            Body = body,
            SenderKind = ChatMessageSenderKind.Visitor,
            CreationTime = DateTime.UtcNow
        });
        _anonymousDraft = string.Empty;
        var preview = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SenderKind = ChatMessageSenderKind.Assistant,
            CreationTime = DateTime.UtcNow
        };
        MessengerState.IsWaitingForAiResponse = true;
        var replyText = await ReadChatReplyAsync(new SufiAISendChatMessageInput
        {
            WorkspaceName = _workspaceName,
            ModelConfigurationId = _modelConfigurationId,
            Message = body,
            ReasoningEffort = _reasoningEffort,
            OpenAIApiMode = _apiMode,
            ConversationHistory = history
        }, sessionId: null, async text =>
        {
            preview.Body = text;
            MessengerState.IsWaitingForAiResponse = false;
            if (_anonymousMessages.All(message => message.Id != preview.Id))
            {
                _anonymousMessages.Add(preview);
            }

            await InvokeAsync(StateHasChanged);
        });

        MessengerState.IsWaitingForAiResponse = false;
        if (replyText.Length == 0)
        {
            if (!_replyCancelledByUser)
            {
                preview.Body = TurnFailureText();
                if (_anonymousMessages.All(message => message.Id != preview.Id))
                {
                    _anonymousMessages.Add(preview);
                }
            }
        }
        else if (_anonymousMessages.All(message => message.Id != preview.Id))
        {
            preview.Body = replyText;
            _anonymousMessages.Add(preview);
        }

        await InvokeAsync(StateHasChanged);
        await SaveAnonymousTranscriptAsync();
    }

    private string TurnFailureText()
    {
        if (!string.IsNullOrWhiteSpace(_turnFailureNotice))
        {
            return _turnFailureNotice;
        }

        var fallback = L["WorkspaceChat:ReplyFailed"];
        return string.IsNullOrWhiteSpace(fallback.Value) ? "WorkspaceChat:ReplyFailed" : fallback.Value;
    }

    private string DescribeTurnFailure(Exception exception)
    {
        if (exception is Volo.Abp.BusinessException business && !string.IsNullOrWhiteSpace(business.Code))
        {
            var localized = L[business.Code];
            if (!localized.ResourceNotFound && !string.IsNullOrWhiteSpace(localized.Value))
            {
                return localized.Value;
            }
        }

        var fallback = L["WorkspaceChat:ReplyFailed"];
        return string.IsNullOrWhiteSpace(fallback.Value) ? "WorkspaceChat:ReplyFailed" : fallback.Value;
    }

    private async Task<string> ReadChatReplyAsync(
        SufiAISendChatMessageInput input,
        Guid? sessionId,
        Func<string, Task> onPreview)
    {
        // sufi-chain#551: no timer. The turn ends when the user presses Stop, the circuit closes, or the app shuts down.
        _turnFailureNotice = null;
        _turnCancellation?.Dispose();
        _turnCancellation = CancellationTokenSource.CreateLinkedTokenSource(ComponentCancellationToken);
        var turn = _turnCancellation;
        try
        {
            var response = await ChatAppService.SendMessageAsync(input, turn.Token);
            var text = response.Message ?? string.Empty;
            if (text.Length > 0)
            {
                await onPreview(text);
            }

            return text;
        }
        catch (OperationCanceledException) when (turn.IsCancellationRequested)
        {
            if (!ComponentCancellationToken.IsCancellationRequested)
            {
                _replyCancelledByUser = true;
            }

            MessengerState.IsWaitingForAiResponse = false;
            Logger.LogInformation(
                "Workspace chat reply was cancelled. SessionId={SessionId} UserStop={UserStop}",
                sessionId,
                _replyCancelledByUser);
            return string.Empty;
        }
        catch (Exception exception)
        {
            MessengerState.IsWaitingForAiResponse = false;
            _turnFailureNotice = DescribeTurnFailure(exception);
            Logger.LogWarning(
                exception,
                "Workspace chat reply failed. SessionId={SessionId}",
                sessionId);
            return string.Empty;
        }
        finally
        {
            if (ReferenceEquals(_turnCancellation, turn))
            {
                _turnCancellation = null;
            }

            turn.Dispose();
        }
    }

    /// <summary>sufi-chain#551: Stop cancels the in-flight model call. It does not start a timer.</summary>
    private Task StopTurnAsync()
    {
        _replyCancelledByUser = true;
        try
        {
            _turnCancellation?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        return Task.CompletedTask;
    }

    private async Task<List<SufiAIChatAttachmentInput>> BuildAttachmentsAsync(IReadOnlyList<Guid> fileIds)
    {
        var attachments = new List<SufiAIChatAttachmentInput>();
        var fileStorage = TryGetFileStorage();
        if (fileStorage == null)
        {
            return attachments;
        }

        foreach (var fileId in fileIds)
        {
            FileContentBytesDto content;
            try
            {
                content = await fileStorage.GetContentAsync(fileId);
            }
            catch (AbpAuthorizationException)
            {
                continue;
            }

            if (content.Content == null || content.Content.Length == 0)
            {
                continue;
            }

            var mime = string.IsNullOrWhiteSpace(content.MimeType) ? "application/octet-stream" : content.MimeType;
            var isImage = mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
            var isPdf = string.Equals(mime, "application/pdf", StringComparison.OrdinalIgnoreCase)
                        || content.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
            if (isImage && _selectedRoute?.AcceptsImageInput != true)
            {
                continue;
            }

            if (!isImage && (!isPdf || _selectedRoute?.AcceptsFileInput != true))
            {
                continue;
            }

            attachments.Add(new SufiAIChatAttachmentInput
            {
                Type = isImage ? "image" : "file",
                DataUrl = $"data:{mime};base64,{Convert.ToBase64String(content.Content)}",
                FileName = string.IsNullOrWhiteSpace(content.FileName) ? null : content.FileName,
                MimeType = mime
            });
        }

        return attachments;
    }

    private async Task LoadSavedSessionsAsync()
    {
        if (_workspaceId is not Guid workspaceId)
        {
            return;
        }

        try
        {
            var result = await SessionAppService.GetMySessionsAsync(new GetMyChatSessionsInput
            {
                Origin = ChatSessionOrigin.WorkspaceChat,
                ConversationKind = ConversationKind.Assistant,
                ExternalOrchestration = true,
                MaxResultCount = 50
            });
            MessengerState.Sessions = result.Items
                .Where(session => session.AssistantWorkspaceId == workspaceId)
                .ToList();
        }
        catch (AbpAuthorizationException)
        {
            MessengerState.Sessions = new List<ChatSessionListDto>();
        }

        MessengerState.NotifyStateChanged();
    }

    private async Task LoadTranscriptionAvailabilityAsync(Guid workspaceId)
    {
        try
        {
            var configurations = await ModelAppService.GetModelConfigurationsAsync(workspaceId);
            _hasTranscriptionRoute = configurations.Any(configuration =>
                configuration.IsEnabled &&
                configuration.CapabilityType == AICapabilityType.AudioTranscription);
        }
        catch (AbpAuthorizationException)
        {
            _hasTranscriptionRoute = false;
        }
    }

    private async Task RefreshCapabilitiesAsync()
    {
        ChatComposerCapabilitiesDto capabilities;
        try
        {
            capabilities = await ComposerCapabilitiesAppService.GetAsync(MessengerState.SelectedSessionId);
        }
        catch (AbpAuthorizationException)
        {
            capabilities = new ChatComposerCapabilitiesDto();
        }

        capabilities.CanShareLocation = false;
        var allowFiles = _savedMode && HasSelectedSession && (AcceptsImage || AcceptsFile);
        capabilities.CanAttachFiles = capabilities.CanAttachFiles && allowFiles;
        capabilities.CanRecordVoice = ComposerVoiceVisibility.CanRecord(
            capabilities.CanRecordVoice,
            _savedMode,
            HasSelectedSession,
            _hasTranscriptionRoute);
        var fileTypes = ChatAttachmentAllowedFileTypes.None;
        if (AcceptsImage)
        {
            fileTypes |= ChatAttachmentAllowedFileTypes.Image;
        }

        if (AcceptsFile)
        {
            fileTypes |= ChatAttachmentAllowedFileTypes.Document;
        }

        capabilities.AllowedFileTypes = fileTypes;
        _capabilities = capabilities;
        MessengerState.ComposerCapabilities = capabilities;
        MessengerState.NotifyStateChanged();
    }

    private async Task<bool> ReadSavedModeAsync(Guid workspaceId)
    {
        var stored = await SessionStorage.GetItemAsync(ModeKey(workspaceId));
        return !string.Equals(stored, "anonymous", StringComparison.OrdinalIgnoreCase);
    }

    private async Task LoadAnonymousTranscriptAsync(Guid workspaceId)
    {
        var json = await SessionStorage.GetItemAsync(TranscriptKey(workspaceId));
        if (string.IsNullOrWhiteSpace(json))
        {
            _anonymousMessages = new List<ChatMessageDto>();
            return;
        }

        try
        {
            var stored = JsonSerializer.Deserialize<List<StoredTurn>>(json) ?? new List<StoredTurn>();
            _anonymousMessages = stored.Select(turn => new ChatMessageDto
            {
                Id = Guid.NewGuid(),
                Body = turn.Body,
                SenderKind = turn.IsAssistant ? ChatMessageSenderKind.Assistant : ChatMessageSenderKind.Visitor,
                CreationTime = DateTime.UtcNow
            }).ToList();
        }
        catch (JsonException)
        {
            _anonymousMessages = new List<ChatMessageDto>();
        }
    }

    private Task SaveAnonymousTranscriptAsync()
    {
        if (_workspaceId is not Guid workspaceId)
        {
            return Task.CompletedTask;
        }

        var json = JsonSerializer.Serialize(_anonymousMessages.Select(message => new StoredTurn
        {
            IsAssistant = message.SenderKind == ChatMessageSenderKind.Assistant,
            Body = message.Body
        }));
        return SessionStorage.SetItemAsync(TranscriptKey(workspaceId), json).AsTask();
    }

    private string ModeKey(Guid workspaceId)
    {
        var tenantKey = CurrentTenant.Id?.ToString("N") ?? "host";
        return $"sufiai.workspace-chat.mode:{tenantKey}:{workspaceId:N}";
    }

    private string TranscriptKey(Guid workspaceId)
    {
        var tenantKey = CurrentTenant.Id?.ToString("N") ?? "host";
        return $"sufiai.workspace-chat.transcript:{tenantKey}:{workspaceId:N}";
    }

    private IFileStorageIntegrationService? TryGetFileStorage()
    {
        if (_fileStorageResolved)
        {
            return _fileStorage;
        }

        _fileStorageResolved = true;
        _fileStorage = ScopedServices.GetService<IFileStorageIntegrationService>();
        return _fileStorage;
    }

    private static string BuildTitle(string body)
    {
        var trimmed = body.Trim();
        return trimmed.Length <= 80 ? trimmed : trimmed[..80];
    }

    private static ChatSessionListDto ToListItem(ChatSessionDto session)
    {
        return new ChatSessionListDto
        {
            Id = session.Id,
            Title = session.Title,
            Status = session.Status,
            ConversationKind = session.ConversationKind,
            AccessMode = session.AccessMode,
            ChannelOrigin = session.ChannelOrigin,
            AssistantWorkspaceId = session.AssistantWorkspaceId,
            AssistantWorkspaceName = session.AssistantWorkspaceName,
            Origin = session.Origin,
            CreationTime = session.CreationTime,
            LastMessageTime = session.LastMessageTime
        };
    }

    private sealed class StoredTurn
    {
        public bool IsAssistant { get; set; }

        public string Body { get; set; } = string.Empty;
    }
}
