using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;

public partial class ChatConversationList : ChatPublicComponentBase
{
    [Parameter]
    public IEnumerable<ChatSessionListDto> Sessions { get; set; } = Enumerable.Empty<ChatSessionListDto>();

    [Parameter]
    public Guid? SelectedSessionId { get; set; }

    [Parameter]
    public EventCallback<Guid> SelectedSessionIdChanged { get; set; }

    [Parameter]
    public new bool IsLoading { get; set; }

    [Parameter]
    public string? Class { get; set; }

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
    public RenderFragment? EmptyTemplate { get; set; }

    protected bool IsSelected(ChatSessionListDto session)
    {
        return SelectedSessionId == session.Id;
    }

    protected async Task SelectSessionAsync(ChatSessionListDto session)
    {
        SelectedSessionId = session.Id;
        await SelectedSessionIdChanged.InvokeAsync(session.Id);
    }

    protected string GetSessionTitle(ChatSessionListDto session) =>
        ChatSessionUiTitle.GetTitle(session, key => L[key]);

    protected string GetSessionAvatarVariant(ChatSessionListDto session) =>
        ChatSessionUiAvatar.GetCssVariant(session);

    protected bool ShouldShowSessionIconAvatar(ChatSessionListDto session) =>
        ChatSessionUiAvatar.UsesIconAvatar(session);

    protected string GetSessionIconName(ChatSessionListDto session) =>
        ChatSessionUiAvatar.GetIconName(session);

    protected string GetSessionInitials(ChatSessionListDto session) =>
        ChatSessionUiAvatar.GetInitials(GetSessionTitle(session));
}
