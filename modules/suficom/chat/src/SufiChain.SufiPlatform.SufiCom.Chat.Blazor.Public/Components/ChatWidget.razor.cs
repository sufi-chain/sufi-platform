using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatWidget : ChatPublicComponentBase
{
    [Parameter]
    public ChatMessengerState? State { get; set; }

    /// <summary>Public binding key used to initialize a bot panel in place of the messenger.</summary>
    [Parameter]
    public string? BotBindingKey { get; set; }

    /// <summary>When set, replaces the messenger shell. The bot UI lives in the chat-bot module.</summary>
    [Parameter]
    public RenderFragment? BotPanel { get; set; }

    [Parameter]
    public string? SignInUrl { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public EventCallback<Guid> OnSessionSelected { get; set; }

    [Parameter]
    public EventCallback<ChatComposerSendRequest> OnSendMessage { get; set; }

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
    public RenderFragment? ComposerToolbar { get; set; }

    [Parameter]
    public RenderFragment? TrailingActions { get; set; }

    [Parameter]
    public RenderFragment<ChatMessageDto>? MessageActions { get; set; }

    [Parameter]
    public RenderFragment? EmptySelection { get; set; }

    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    private bool _isOpen;

    protected override void OnInitialized()
    {
        if (State != null)
        {
            State.StateChanged += OnStateChanged;
        }
    }

    protected void ToggleWidget()
    {
        _isOpen = !_isOpen;
    }

    protected void CloseWidget()
    {
        _isOpen = false;
    }

    protected void OnStateChanged()
    {
        InvokeAsync(StateHasChanged);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && State != null)
        {
            State.StateChanged -= OnStateChanged;
        }

        base.Dispose(disposing);
    }
}
