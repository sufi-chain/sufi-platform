using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatSessionHeader : ChatPublicComponentBase
{
    [Parameter]
    public ChatSessionDto? Session { get; set; }

    [Parameter]
    public bool ShowBackButton { get; set; }

    [Parameter]
    public EventCallback OnBack { get; set; }

    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public RenderFragment? HeaderActions { get; set; }

    [Parameter]
    public bool AllowRename { get; set; }

    [Parameter]
    public bool AllowClose { get; set; }

    [Parameter]
    public bool AllowDelete { get; set; }

    [Parameter]
    public bool AllowNewConversation { get; set; }

    [Parameter]
    public EventCallback OnRename { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback OnDelete { get; set; }

    [Parameter]
    public EventCallback OnNewConversation { get; set; }

    protected bool _sessionMenuOpen;

    protected bool ShowSessionMenu =>
        AllowRename || AllowClose || AllowDelete || AllowNewConversation;

    protected string GetSessionTitle() =>
        ChatSessionUiTitle.GetTitle(Session, key => L[key], CurrentUser.Id);

    protected async Task OnBackInternal()
    {
        await OnBack.InvokeAsync();
    }

    protected Task OnRenameInternalAsync() => OnRename.InvokeAsync();

    protected Task OnCloseInternalAsync() => OnClose.InvokeAsync();

    protected Task OnDeleteInternalAsync() => OnDelete.InvokeAsync();

    protected Task OnNewConversationInternalAsync() => OnNewConversation.InvokeAsync();
}
