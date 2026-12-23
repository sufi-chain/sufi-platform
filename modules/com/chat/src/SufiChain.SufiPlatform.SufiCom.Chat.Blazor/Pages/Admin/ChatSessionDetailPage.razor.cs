using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.SufiCom.Chat.Transcripts;
using SufiChain.SufiBlazor.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

[Authorize]
public partial class ChatSessionDetailPage : ChatComponentBase, IAsyncDisposable
{
    [Parameter]
    public Guid Id { get; set; }

    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    [Inject]
    protected IChatMessageAppService MessageAppService { get; set; } = default!;

    [Inject]
    protected IConversationLinkAppService LinkAppService { get; set; } = default!;

    [Inject]
    protected IChatTranscriptExporter TranscriptExporter { get; set; } = default!;

    [Inject]
    protected IChatComposerCapabilitiesAppService ComposerCapabilitiesAppService { get; set; } = default!;

    [Inject]
    protected IChatHubClientService HubClientService { get; set; } = default!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    protected IPageLayout PageLayout { get; set; } = default!;

    protected ChatSessionDto? Session { get; set; }

    protected List<ChatMessageDto> Messages { get; set; } = new();

    protected List<ConversationLinkDto> Links { get; set; } = new();

    protected ChatComposerCapabilitiesDto? ComposerCapabilities { get; set; }

    protected string DraftMessage { get; set; } = string.Empty;

    protected List<Guid> DraftAttachmentFileIds { get; set; } = new();

    protected ChatMessageMetadataModel? DraftMetadata { get; set; }

    protected string? TranscriptText { get; set; }

    protected bool IsLoadingMessages { get; set; }

    protected bool IsExporting { get; set; }

    protected bool IsClosing { get; set; }

    protected bool IsSendingMessage { get; set; }

    protected string? SendError { get; set; }

    protected Guid PendingClientMessageId { get; set; }

    protected bool CanClose { get; set; }

    protected bool CanSendMessages { get; set; }

    protected bool IsTransferOpen { get; set; }

    protected Guid? JoinedHubSessionId { get; set; }

    /// <summary>
    /// Admins/operators with send permission and an open session can compose.
    /// Operators with view-only permission see the timeline and a disabled composer.
    /// </summary>
    protected bool IsComposerDisabled =>
        !CanSendMessages ||
        IsSendingMessage ||
        Session?.Status == ChatSessionStatus.Closed;

    protected override async Task OnInitializedAsync()
    {
        HubClientService.MessageReceived += OnMessageReceivedAsync;
        HubClientService.SessionUpdated += OnSessionUpdatedAsync;
        HubClientService.Reconnected += OnHubReconnectedAsync;
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            Session = await SessionAppService.GetAsync(Id);
            var sessionName = FirstText(Session?.Title, Session?.ChannelName, Session?.AssistantWorkspaceName);
            if (!string.IsNullOrWhiteSpace(sessionName))
            {
                PageLayout.Title = sessionName;
            }

            (PageLayout as IPageTrail).SetEntity(sessionName);
            await LoadMessagesAsync();
            Links = await LinkAppService.GetBySessionAsync(Id);
            ComposerCapabilities = await ComposerCapabilitiesAppService.GetAsync(Id);
            CanClose = await AuthorizationService.IsGrantedAsync(ChatPermissions.Sessions.Close);
            CanSendMessages = await AuthorizationService.IsGrantedAsync(ChatPermissions.Messages.Send);

            await JoinHubAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected virtual void OpenTransfer()
    {
        IsTransferOpen = true;
    }

    protected virtual Task OnTransferOpenChanged(bool open)
    {
        IsTransferOpen = open;
        return Task.CompletedTask;
    }

    protected virtual async Task OnTransferredAsync(ChatSessionDto session)
    {
        Session = session;
        await LoadMessagesAsync();
    }

    protected virtual async Task LoadMessagesAsync()
    {
        IsLoadingMessages = true;
        try
        {
            var messages = await MessageAppService.GetListAsync(new GetChatMessageListInput
            {
                SessionId = Id,
                MaxResultCount = 200,
                SkipCount = 0,
                IncludeInternal = true,
                Sorting = "CreationTime"
            });
            Messages = messages.Items.ToList();
        }
        finally
        {
            IsLoadingMessages = false;
        }
    }

    protected virtual async Task JoinHubAsync()
    {
        if (JoinedHubSessionId == Id)
        {
            return;
        }

        if (JoinedHubSessionId.HasValue)
        {
            try
            {
                await HubClientService.LeaveSessionAsync(JoinedHubSessionId.Value);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Failed to leave previous chat hub session {SessionId}", JoinedHubSessionId.Value);
            }
        }

        try
        {
            await HubClientService.EnsureConnectedAsync();
            if (await HubClientService.JoinSessionAsync(Id))
            {
                JoinedHubSessionId = Id;
                await HubClientService.JoinOperatorSessionAsync(Id);
            }
        }
        catch (Exception exception)
        {
            // Realtime is best-effort; the page still works without a live hub connection.
            Logger.LogWarning(exception, "Failed to join chat hub for session {SessionId}", Id);
        }
    }

    protected virtual Task OnMessageReceivedAsync(ChatMessageDto message)
    {
        return InvokeAsync(() =>
        {
            if (message.SessionId != Id)
            {
                return;
            }

            if (Messages.All(item => item.Id != message.Id))
            {
                Messages.Add(message);
            }

            StateHasChanged();
        });
    }

    protected virtual Task OnSessionUpdatedAsync(ChatSessionDto session)
    {
        return InvokeAsync(() =>
        {
            if (session.Id != Id)
            {
                return;
            }

            Session = session;
            StateHasChanged();
        });
    }

    /// <summary>
    /// Called after the SignalR connection auto-reconnects with a new connection id. SignalR
    /// does not restore group memberships across a reconnect, so this page must re-join the
    /// session group or it will silently stop receiving live message/session updates. Messages
    /// are reloaded to recover any push missed during the disconnect window.
    /// </summary>
    protected virtual Task OnHubReconnectedAsync(string? connectionId)
    {
        return InvokeAsync(() => RestoreHubSessionAfterReconnectAsync(connectionId));
    }

    private async Task RestoreHubSessionAfterReconnectAsync(string? connectionId)
    {
        if (JoinedHubSessionId != Id)
        {
            return;
        }

        Logger.LogInformation("Chat session detail hub reconnected; re-joining session group. SessionId={SessionId}, ConnectionId={ConnectionId}",
            Id, connectionId);

        try
        {
            await HubClientService.EnsureConnectedAsync();
            await HubClientService.JoinSessionAsync(Id);
            await HubClientService.JoinOperatorSessionAsync(Id);
            await LoadMessagesAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Failed to restore chat hub session subscription after reconnect. SessionId={SessionId}", Id);
        }

        await InvokeAsync(StateHasChanged);
    }

    protected virtual Task OnDraftChangedAsync(string draft)
    {
        DraftMessage = draft;
        return Task.CompletedTask;
    }

    protected virtual Task OnDraftAttachmentsChangedAsync(List<Guid> attachmentFileIds)
    {
        DraftAttachmentFileIds = attachmentFileIds;
        return Task.CompletedTask;
    }

    protected virtual Task OnDraftMetadataChangedAsync(ChatMessageMetadataModel? metadata)
    {
        DraftMetadata = metadata;
        return Task.CompletedTask;
    }

    protected virtual Task OnGalleryAttachmentsSelectedAsync(IReadOnlyList<Guid> fileIds)
    {
        foreach (var fileId in fileIds)
        {
            if (!DraftAttachmentFileIds.Contains(fileId))
            {
                DraftAttachmentFileIds.Add(fileId);
            }
        }

        return Task.CompletedTask;
    }

    protected virtual async Task OnSendMessageAsync(ChatComposerSendRequest request)
    {
        if (!CanSendMessages)
        {
            return;
        }

        if (Session is not { Status: ChatSessionStatus.Open })
        {
            return;
        }

        var hasContent = !string.IsNullOrWhiteSpace(request.Body) ||
                         request.AttachmentFileIds.Count > 0 ||
                         request.Metadata?.ContentKind == ChatMessageContentKind.Location;

        if (!hasContent)
        {
            return;
        }

        if (PendingClientMessageId == Guid.Empty)
        {
            PendingClientMessageId = Guid.NewGuid();
        }

        IsSendingMessage = true;
        SendError = null;
        try
        {
            var sent = await MessageAppService.SendAsync(new SendChatMessageInput
            {
                SessionId = Id,
                Body = request.Body.Trim(),
                SenderKind = ChatMessageSenderKind.Operator,
                AccessMode = AccessMode.Internal,
                IsInternal = request.IsInternal,
                Metadata = request.Metadata,
                AttachmentFileIds = request.AttachmentFileIds,
                ClientMessageId = PendingClientMessageId
            });

            await LoadMessagesAsync();
            if (Messages.All(item => item.Id != sent.Id))
            {
                Messages.Add(sent);
            }

            DraftMessage = string.Empty;
            DraftAttachmentFileIds.Clear();
            DraftMetadata = null;
            PendingClientMessageId = Guid.Empty;
        }
        catch (Exception exception)
        {
            SendError = L["Chat:SendFailed"];
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSendingMessage = false;
        }
    }

    protected virtual async Task ExportTranscriptAsync()
    {
        IsExporting = true;
        try
        {
            TranscriptText = await TranscriptExporter.ExportAsPlainTextAsync(Id, new ChatTranscriptExportOptions
            {
                IncludeInternalMessages = true,
                IncludeLinks = true
            });
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsExporting = false;
        }
    }

    protected virtual async Task CloseSessionAsync()
    {
        if (Session == null || Session.Status != ChatSessionStatus.Open)
        {
            return;
        }

        var confirmed = await Message.ConfirmAsync(L["CloseSession:Confirm"]);
        if (!confirmed)
        {
            return;
        }

        IsClosing = true;
        try
        {
            await SessionAppService.CloseAsync(Id);
            await Message.SuccessAsync(L["CloseSession:Success"]);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsClosing = false;
        }
    }

    protected virtual void BackToList()
    {
        NavigationManager.NavigateTo("/panel/admin/communications/chat/sessions");
    }

    public async ValueTask DisposeAsync()
    {
        HubClientService.MessageReceived -= OnMessageReceivedAsync;
        HubClientService.SessionUpdated -= OnSessionUpdatedAsync;
        HubClientService.Reconnected -= OnHubReconnectedAsync;

        if (JoinedHubSessionId.HasValue)
        {
            try
            {
                await HubClientService.LeaveSessionAsync(JoinedHubSessionId.Value);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Failed to leave chat hub for session {SessionId}", JoinedHubSessionId.Value);
            }

            JoinedHubSessionId = null;
        }
    }

    protected static SbColor GetStatusChipColor(ChatSessionStatus status) => status switch
    {
        ChatSessionStatus.Open => SbColor.Success,
        ChatSessionStatus.Closed => SbColor.Muted,
        _ => SbColor.Default
    };

    protected static SbColor GetAccessModeChipColor(AccessMode mode) => mode switch
    {
        AccessMode.PublicAnonymous => SbColor.Warning,
        AccessMode.PublicAuthenticated => SbColor.Info,
        AccessMode.Internal => SbColor.Primary,
        _ => SbColor.Default
    };

    protected static string GetParticipantIcon(ChatMessageSenderKind kind) => kind switch
    {
        ChatMessageSenderKind.Visitor => "user",
        ChatMessageSenderKind.Operator => "shield",
        ChatMessageSenderKind.Assistant => "sparkles",
        ChatMessageSenderKind.System => "settings",
        _ => "user"
    };

    private static string? FirstText(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}
