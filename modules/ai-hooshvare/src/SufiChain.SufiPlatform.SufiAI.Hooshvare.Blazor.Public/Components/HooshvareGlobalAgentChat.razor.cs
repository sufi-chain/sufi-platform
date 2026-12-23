using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalAgentChat : IDisposable
{
    [Parameter, EditorRequired] public GlobalAiAgentChoice Agent { get; set; } = default!;
    [Parameter] public string AgentKey { get; set; } = "home";
    [Parameter] public string PagePath { get; set; } = "/";
    [Parameter] public bool OwnPage { get; set; }
    [Parameter] public Guid? AgentProfileId { get; set; }
    [Parameter] public string? Title { get; set; }

    [Parameter] public EventCallback<Guid> SessionReady { get; set; }

    [Inject] protected IChatAgentOrchestratorAppService Orchestrator { get; set; } = default!;
    [Inject] protected IChatSessionAppService Sessions { get; set; } = default!;
    [Inject] protected IChatMessageAppService Messages { get; set; } = default!;
    [Inject] protected IChatQuestionCardAppService QuestionCards { get; set; } = default!;
    [Inject] protected IHooshvareContextUsageAppService ContextUsage { get; set; } = default!;
    [Inject] protected IHooshvareWorkspaceResolver Workspaces { get; set; } = default!;
    [Inject] protected IHooshvareCatalogAppService Catalog { get; set; } = default!;
    [Inject] protected IChatHubClientService ProgressHub { get; set; } = default!;

    private ChatMessengerState _transcript = new();
    private Guid? _sessionId;
    private Guid _workspaceId;
    private Guid? _modelConfigurationId;
    private string? _reasoningEffort;

    private Guid _deskHooshvareId;

    private Guid DeskWorkspaceId =>
        Agent.WorkspaceId != Guid.Empty ? Agent.WorkspaceId : _workspaceId;

    private Guid DeskHooshvareId =>
        Agent.Id != Guid.Empty ? Agent.Id : _deskHooshvareId;
    private bool _sending;
    private string? _sendError;

    private string ConversationTitle =>
        string.IsNullOrWhiteSpace(Title) ? Agent.DisplayName : Title;

    private IReadOnlyList<string> Starters =>
    [
        L["Hooshvare:AgentStarterFindCustomer"].Value,
        L["Hooshvare:AgentStarterMondayReminder"].Value,
        L["Hooshvare:AgentStarterWhatCanYouDo"].Value
    ];

    private string RememberedAgentKey =>
        string.IsNullOrWhiteSpace(AgentKey) ? "home" : AgentKey.Trim();

    protected override async Task OnInitializedAsync()
    {
        try
        {
            ProgressHub.MessageReceived += OnHubMessageReceivedAsync;
            await EnsureDeskWorkspaceAsync();
            await RestoreSessionAsync();
            await EnsureDeskContextAsync();
            await JoinLiveSessionAsync();
            await MergeFromServerAsync();
            if (_sessionId is Guid ready)
            {
                await SessionReady.InvokeAsync(ready);
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Agent session {AgentKey} could not be restored.", RememberedAgentKey);
        }
    }

    public void Dispose()
    {
        ProgressHub.MessageReceived -= OnHubMessageReceivedAsync;
        if (_sessionId is Guid sessionId)
        {
            _ = ProgressHub.LeaveSessionAsync(sessionId);
        }
    }

    private Task SendStarterAsync(string starter) =>
        OnSendMessageAsync(new ChatComposerSendRequest { Body = starter });

    private Task OnShortcutSelectedAsync(string shortcut)
    {
        _transcript.DraftMessage = shortcut;
        _transcript.NotifyStateChanged();
        return InvokeAsync(StateHasChanged);
    }

    private async Task OnSendMessageAsync(ChatComposerSendRequest request)
    {
        if (_sending || string.IsNullOrWhiteSpace(request.Body))
        {
            return;
        }

        var prompt = request.Body.Trim();
        _sendError = null;
        _transcript.ClearDraft();
        _transcript.IsSendingMessage = true;
        _transcript.IsWaitingForAiResponse = true;
        _transcript.NotifyStateChanged();
        _sending = true;
        ChatMessageDto? userMessage = null;

        var progress = await StartProgressAsync();
        try
        {
            await EnsureSessionAsync();
            userMessage = AddLocalMessage(prompt, ChatMessageSenderKind.Operator);
            var result = await Orchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput
            {
                SessionId = _sessionId!.Value,
                UserMessageId = userMessage.Id,
                Text = prompt,
                PageId = GlobalAiLauncherPolicy.Normalize(PagePath),
                Culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
                AgentProfileId = AgentProfileId,
                ModelConfigurationId = request.ModelConfigurationId ?? _modelConfigurationId,
                ReasoningEffort = request.ReasoningEffort ?? _reasoningEffort,
                ProgressTurnId = progress?.TurnId
            });

            await MergeFromServerAsync();

            _transcript.IsWaitingForAiResponse = false;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Agent chat turn failed for session {SessionId}", _sessionId);
            if (userMessage != null)
            {
                _transcript.Messages.Remove(userMessage);
            }

            _transcript.DraftMessage = request.Body;
            _transcript.IsWaitingForAiResponse = false;
            _sendError = L["Hooshvare:AgentTurnFailed"].Value;
        }
        finally
        {
            await StopProgressAsync(progress);
            _sending = false;
            _transcript.IsSendingMessage = false;
            _transcript.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task OnAnswerQuestionAsync(AnswerChatQuestionCardInput input)
    {
        if (_sending)
        {
            return;
        }

        _sending = true;
        _transcript.IsWaitingForAiResponse = true;
        _transcript.NotifyStateChanged();
        var progress = await StartProgressAsync();
        try
        {
            await QuestionCards.AnswerAsync(input);
            var answer = AnswerText(input);
            if (!string.IsNullOrWhiteSpace(answer))
            {
                await EnsureSessionAsync();
                var userMessage = AddLocalMessage(answer, ChatMessageSenderKind.Operator);
                await Orchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput
                {
                    SessionId = _sessionId!.Value,
                    UserMessageId = userMessage.Id,
                    Text = answer,
                    PageId = GlobalAiLauncherPolicy.Normalize(PagePath),
                    Culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
                    AgentProfileId = AgentProfileId,
                    ModelConfigurationId = _modelConfigurationId,
                    ReasoningEffort = _reasoningEffort,
                    ProgressTurnId = progress?.TurnId
                });
            }

            await MergeFromServerAsync();
            _transcript.IsWaitingForAiResponse = false;
        }
        catch (Exception)
        {
            _transcript.IsWaitingForAiResponse = false;
        }
        finally
        {
            await StopProgressAsync(progress);
            _sending = false;
            _transcript.NotifyStateChanged();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task<ChatTurnProgressSubscription?> StartProgressAsync()
    {
        try
        {
            var subscription = await ChatTurnProgressSubscription.StartAsync(
                ProgressHub,
                progress =>
                {
                    _transcript.ApplyAssistantProgress(progress);
                    return InvokeAsync(StateHasChanged);
                },
                Logger);
            _transcript.BeginProgressTurn(subscription.TurnId);
            return subscription;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Agent chat could not subscribe to tool progress.");
            return null;
        }
    }

    private async Task StopProgressAsync(ChatTurnProgressSubscription? subscription)
    {
        _transcript.EndProgressTurn();
        if (subscription != null)
        {
            await subscription.DisposeAsync();
        }
    }

    private async Task EnsureSessionAsync()
    {
        if (_sessionId.HasValue)
        {
            return;
        }

        var session = await Sessions.CreateAsync(new CreateChatSessionInput
        {
            AccessMode = AccessMode.Internal,
            ConversationKind = ConversationKind.Assistant,
            ChannelOrigin = ChannelOrigin.Admin,
            AssistantWorkspaceId = Agent.WorkspaceId == Guid.Empty ? null : Agent.WorkspaceId,
            AssistantWorkspaceName = string.IsNullOrWhiteSpace(Agent.WorkspaceName) ? null : Agent.WorkspaceName,
            ExternalOrchestration = true,
            Origin = ChatSessionOrigin.Contextual,
            ExtraProperties = new ExtraPropertyDictionary
            {
                [ChatAgentSessionStamp.AgentKey] = RememberedAgentKey
            },
            Participants = CurrentUser.Id is Guid userId
                ? new List<AddChatParticipantInput>
                {
                    new()
                    {
                        UserId = userId,
                        ParticipantKind = ChatMessageSenderKind.Operator,
                        DisplayName = CurrentUser.UserName
                    }
                }
                : new List<AddChatParticipantInput>()
        });
        _sessionId = session.Id;
        await EnsureDeskContextAsync();
        await JoinLiveSessionAsync();
    }

    private async Task JoinLiveSessionAsync()
    {
        if (_sessionId is not Guid sessionId)
        {
            return;
        }

        try
        {
            await ProgressHub.EnsureConnectedAsync();
            await ProgressHub.JoinSessionAsync(sessionId);
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Agent chat could not join live session {SessionId}.", sessionId);
        }
    }

    private Task OnHubMessageReceivedAsync(ChatMessageDto message)
    {
        return InvokeAsync(() =>
        {
            if (_sessionId is not Guid sessionId || message.SessionId != sessionId)
            {
                return;
            }

            _transcript.MergeServerMessages(new[] { message });
            if (message.SenderKind == ChatMessageSenderKind.Assistant)
            {
                _transcript.IsWaitingForAiResponse = false;
                _transcript.CompleteAiResponseWait();
            }

            StateHasChanged();
        });
    }

    private async Task StartNewChatAsync()
    {
        try
        {
            if (_sessionId is Guid previous)
            {
                await ProgressHub.LeaveSessionAsync(previous);
            }

            _sessionId = null;
            _transcript = new ChatMessengerState();
            _sendError = null;
            await EnsureSessionAsync();
            await MergeFromServerAsync();
            if (_sessionId is Guid ready)
            {
                await SessionReady.InvokeAsync(ready);
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Agent new chat failed for {AgentKey}.", RememberedAgentKey);
            _sendError = L["Hooshvare:AgentTurnFailed"].Value;
        }

        await InvokeAsync(StateHasChanged);
    }

    private Task OnModelConfigurationChangedAsync(Guid? modelConfigurationId)
    {
        _modelConfigurationId = modelConfigurationId;
        return Task.CompletedTask;
    }

    private Task OnReasoningEffortChangedAsync(string? reasoningEffort)
    {
        _reasoningEffort = reasoningEffort;
        return Task.CompletedTask;
    }

    private async Task EnsureDeskWorkspaceAsync()
    {
        try
        {
            var home = await Catalog.GetByKeyAsync(PlatformHooshvareKeys.ChatHomeAgent);
            if (home.Id != Guid.Empty)
            {
                _deskHooshvareId = home.Id;
            }

            if (home.WorkspaceId != Guid.Empty)
            {
                _workspaceId = home.WorkspaceId;
                return;
            }
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Agent home hooshvare was not resolved for {AgentKey}", RememberedAgentKey);
        }

        if (Agent.WorkspaceId != Guid.Empty)
        {
            return;
        }

        try
        {
            var workspace = await Workspaces.ResolveAsync(Guid.Empty);
            _workspaceId = workspace.WorkspaceId;
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Agent desk workspace was not resolved for {AgentKey}", RememberedAgentKey);
        }
    }

    private async Task EnsureDeskContextAsync()
    {
        if (_sessionId is not Guid sessionId)
        {
            return;
        }

        try
        {
            await ContextUsage.EnsureDeskSessionAsync(sessionId);
        }
        catch (Exception exception)
        {
            Logger.LogDebug(exception, "Desk context meter was not opened for session {SessionId}", sessionId);
        }
    }

    private async Task RestoreSessionAsync()
    {
        var page = await Sessions.GetMySessionsAsync(new GetMyChatSessionsInput
        {
            ExternalOrchestration = true,
            ConversationKind = ConversationKind.Assistant,
            MaxResultCount = 30
        });
        var match = page.Items.FirstOrDefault(item => SameAgent(item.ExtraProperties));
        if (match != null)
        {
            _sessionId = match.Id;
        }
    }

    private async Task MergeFromServerAsync()
    {
        if (!_sessionId.HasValue)
        {
            return;
        }

        var page = await Messages.GetListAsync(new GetChatMessageListInput
        {
            SessionId = _sessionId.Value,
            MaxResultCount = 100
        });
        _transcript.MergeServerMessages(page.Items);
    }

    private static string? AnswerText(AnswerChatQuestionCardInput input)
    {
        return !string.IsNullOrWhiteSpace(input.CustomText)
            ? input.CustomText.Trim()
            : input.SelectedReplyValue?.Trim();
    }

    private bool SameAgent(ExtraPropertyDictionary properties)
    {
        if (!properties.TryGetValue(ChatAgentSessionStamp.AgentKey, out var value) || value == null)
        {
            return false;
        }

        var text = value is JsonElement element
            ? element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString()
            : value.ToString();
        return string.Equals(text, RememberedAgentKey, StringComparison.OrdinalIgnoreCase);
    }

    private ChatMessageDto AddLocalMessage(string body, ChatMessageSenderKind senderKind)
    {
        var message = new ChatMessageDto
        {
            Id = Guid.NewGuid(),
            SessionId = _sessionId ?? Guid.Empty,
            Body = body,
            SenderKind = senderKind,
            CreationTime = DateTime.UtcNow
        };
        if (senderKind == ChatMessageSenderKind.Operator)
        {
            message.ExtraProperties[ChatMessageExtraPropertyKeys.ClientMessageId] = message.Id.ToString("D");
        }

        _transcript.Messages.Add(message);
        return message;
    }
}
