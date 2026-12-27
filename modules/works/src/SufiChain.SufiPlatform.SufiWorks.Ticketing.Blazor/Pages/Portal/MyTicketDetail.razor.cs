using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Pages.Portal;

public partial class MyTicketDetail : TicketingComponentBase
{
    private static class LoadingKeys
    {
        public const string Load = "load";
    }

    [Parameter] public Guid TicketId { get; set; }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private ITicketPortalAppService TicketPortalAppService => LazyGetRequiredService(ref _ticketPortalAppService);
    private ITicketPortalAppService? _ticketPortalAppService;

    private TicketDto? _ticket;
    private List<TicketCommentDto> _publicComments = new();
    private List<ChatTimelineMessage> _conversationMessages = new();

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _ticket = await TicketPortalAppService.GetMyAsync(TicketId);
            _publicComments = _ticket?.Comments
                .Where(c => !c.IsInternalNote)
                .OrderBy(c => c.CreationTime)
                .ToList() ?? new();
            _conversationMessages = MapComments(_publicComments);
            PageLayout.Title = _ticket?.Number ?? L["Menu:MyTickets"];
            (PageLayout as IPageTrail).SetEntity(_ticket?.Number);
        }, LoadingKeys.Load);
    }

    private async Task RefreshAsync()
    {
        await LoadAsync();
    }

    private async Task OnComposerSentAsync()
    {
        await Message.SuccessAsync(L["Ticketing:Saved"]);
        // Soft refresh — avoid Load spinner remounting the composer.
        _ticket = await TicketPortalAppService.GetMyAsync(TicketId);
        _publicComments = _ticket?.Comments
            .Where(c => !c.IsInternalNote)
            .OrderBy(c => c.CreationTime)
            .ToList() ?? new();
        _conversationMessages = MapComments(_publicComments);
    }

    private List<ChatTimelineMessage> MapComments(IEnumerable<TicketCommentDto> comments)
    {
        return comments
            .Select(comment => TicketCommentTimelineMapper.ToTimelineMessage(
                comment,
                L[$"Ticketing:Sender:{comment.SenderKind}"].Value))
            .ToList();
    }

    private Task BackAsync()
    {
        NavigationManager.NavigateTo("/panel/portal/works/my-tickets");
        return Task.CompletedTask;
    }

    private SbColor GetPriorityColor(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => SbColor.Muted,
        TicketPriority.Normal => SbColor.Info,
        TicketPriority.High => SbColor.Warning,
        TicketPriority.Urgent => SbColor.Danger,
        TicketPriority.Critical => SbColor.Danger,
        _ => SbColor.Default
    };

    private string GetPriorityText(TicketPriority priority) => L[$"TicketPriority:{priority}"];
}
