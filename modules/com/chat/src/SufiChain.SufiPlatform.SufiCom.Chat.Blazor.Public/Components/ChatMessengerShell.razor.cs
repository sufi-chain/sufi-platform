using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatMessengerShell : ChatPublicComponentBase
{
    private bool _contextPanelPinned;

    [Parameter]
    public ChatMessengerState State { get; set; } = default!;

    [Parameter]
    public bool ShowContextPanel { get; set; } = true;

    [Parameter]
    public bool ContextPanelPinned { get; set; }

    [Parameter]
    public bool AllowContextPanelUnpin { get; set; } = true;

    [Parameter]
    public bool ShowConversationList { get; set; } = true;

    /// <summary>
    /// When false, the shell shows the timeline only. Use this when another
    /// surface (for example a document-editor prompt) owns send.
    /// </summary>
    [Parameter]
    public bool ShowComposer { get; set; } = true;

    [Parameter]
    public ChatComposerProfile ComposerProfile { get; set; } = ChatComposerProfile.Messenger;

    [Parameter]
    public bool RequireSessionForRichActions { get; set; } = true;

    [Parameter]
    public RenderFragment? AfterHeader { get; set; }

    [Parameter]
    public string? SignInUrl { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public EventCallback<Guid> OnSessionSelected { get; set; }

    [Parameter]
    public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

    [Parameter]
    public EventCallback<AnswerChatQuestionCardInput> OnAnswerQuestion { get; set; }

    /// <summary>sufi-chain#551: cancels the assistant turn while the composer is sending.</summary>
    [Parameter]
    public EventCallback OnStop { get; set; }

    [Parameter]
    public RenderFragment? ConversationListSections { get; set; }

    [Parameter]
    public RenderFragment? ListHeader { get; set; }

    [Parameter]
    public RenderFragment? ListFooter { get; set; }

    [Parameter]
    public RenderFragment<ChatSessionListDto>? ItemTemplate { get; set; }

    [Parameter]
    public RenderFragment<ChatSessionListDto>? ItemTrailing { get; set; }

    [Parameter]
    public RenderFragment? HeaderActions { get; set; }

    [Parameter]
    public bool AllowRenameSession { get; set; }

    [Parameter]
    public bool AllowCloseSession { get; set; }

    [Parameter]
    public bool AllowDeleteSession { get; set; }

    [Parameter]
    public bool AllowNewAssistantSession { get; set; }

    [Parameter]
    public EventCallback OnRenameSession { get; set; }

    [Parameter]
    public EventCallback OnCloseSession { get; set; }

    [Parameter]
    public EventCallback OnDeleteSession { get; set; }

    [Parameter]
    public EventCallback OnNewAssistantSession { get; set; }

    [Parameter]
    public RenderFragment? ContextPanel { get; set; }

    [Parameter]
    public RenderFragment? ContextPanelHeader { get; set; }

    [Parameter]
    public RenderFragment? ComposerToolbar { get; set; }

    /// <summary>Send-adjacent composer cluster (shortcut popover).</summary>
    [Parameter]
    public RenderFragment? TrailingActions { get; set; }

    [Parameter]
    public bool HideEmoji { get; set; }

    [Parameter]
    public bool HideVoice { get; set; }

    [Parameter]
    public string? VoiceUnavailableHint { get; set; }

    [Parameter]
    public bool HideAttachments { get; set; }

    [Parameter]
    public bool? ModelAcceptsImageInput { get; set; }

    [Parameter]
    public bool? ModelAcceptsFileInput { get; set; }

    [Parameter]
    public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter]
    public RenderFragment? EmptySelection { get; set; }

    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    protected bool IsMobileTimelineView =>
        State.MobileView == ChatMessengerMobileView.Timeline;

    protected bool IsSignupRequired => State.SignupRequired != null;

    protected string? SignupRequiredLocalizationKey => State.SignupRequired?.LocalizationKey;

    [Parameter]
    public bool BlockSend { get; set; }

    protected bool IsComposerDisabled =>
        BlockSend ||
        State.IsSendingMessage ||
        State.SelectedSession?.Status == ChatSessionStatus.Closed;

    protected bool IsAssistantConversation =>
        ComposerProfile == ChatComposerProfile.Hooshvare ||
        State.SelectedSession?.ConversationKind == ConversationKind.Assistant;

    protected override void OnInitialized()
    {
        State.StateChanged += OnStateChanged;
        ApplyContextPanelPinConstraints();
    }

    protected override void OnParametersSet()
    {
        ApplyContextPanelPinConstraints();
    }

    protected string GetShellClass()
    {
        if (!ShowConversationList)
        {
            if (!ShowContextPanel)
            {
                return "chat-messenger-shell--conversation-only";
            }

            return _contextPanelPinned
                ? "chat-messenger-shell--conversation-context chat-messenger-shell--context-pinned"
                : "chat-messenger-shell--conversation-context";
        }

        if (!ShowContextPanel)
        {
            return "chat-messenger-shell--two-column";
        }

        return _contextPanelPinned
            ? "chat-messenger-shell--three-column chat-messenger-shell--context-pinned"
            : "chat-messenger-shell--three-column";
    }

    protected string GetListPaneClass()
    {
        if (State.MobileView == ChatMessengerMobileView.Timeline)
        {
            return "chat-messenger-shell__pane--hidden-mobile";
        }

        return string.Empty;
    }

    protected string GetMainPaneClass()
    {
        var classes = new List<string>();
        if (!ShowComposer)
        {
            classes.Add("chat-messenger-shell__main--no-composer");
        }

        if (ShowConversationList && State.MobileView == ChatMessengerMobileView.ConversationList)
        {
            classes.Add("chat-messenger-shell__pane--hidden-mobile");
        }

        return string.Join(' ', classes);
    }

    protected string GetContextPaneClass()
    {
        return "chat-messenger-shell__pane--hidden-mobile";
    }

    protected Task OnContextPanelPinnedChangedAsync(bool pinned)
    {
        _contextPanelPinned = AllowContextPanelUnpin ? pinned : true;
        return Task.CompletedTask;
    }

    private void ApplyContextPanelPinConstraints()
    {
        if (ContextPanelPinned || !AllowContextPanelUnpin)
        {
            _contextPanelPinned = true;
        }
    }

    protected async Task OnSessionSelectedAsync(Guid sessionId)
    {
        State.SelectSession(sessionId);
        await OnSessionSelected.InvokeAsync(sessionId);
    }

    protected Task OnBackAsync()
    {
        State.ShowConversationList();
        return Task.CompletedTask;
    }

    protected Task OnDraftChangedAsync(string draft)
    {
        State.DraftMessage = draft;
        return Task.CompletedTask;
    }

    protected Task OnDraftAttachmentsChangedAsync(List<Guid> attachmentFileIds)
    {
        State.DraftAttachmentFileIds = attachmentFileIds;
        return Task.CompletedTask;
    }

    protected Task OnDraftMetadataChangedAsync(ChatMessageMetadataModel? metadata)
    {
        State.DraftMetadata = metadata;
        return Task.CompletedTask;
    }

    protected async Task OnSendAsync(ChatComposerSendRequest request)
    {
        await OnSendMessage.InvokeAsync(request);
    }

    protected void OnStateChanged()
    {
        InvokeAsync(StateHasChanged);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            State.StateChanged -= OnStateChanged;
        }

        base.Dispose(disposing);
    }
}
