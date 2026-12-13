using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;

public partial class BotSessionsPage
{
    [Inject]
    protected IBotSessionAppService Sessions { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public Guid BotId { get; set; }

    private readonly List<BotSessionStateDto> _sessions = new();

    protected override async Task OnParametersSetAsync()
    {
        await ReloadAsync();
    }

    protected void Back() => Navigation.NavigateTo($"/panel/admin/communications/chat-bot/bots/{BotId}");

    protected void OpenConversation(Guid chatSessionId) =>
        Navigation.NavigateTo($"/panel/admin/communications/chat/sessions/{chatSessionId}");

    protected async Task HandOffAsync(Guid id)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await Sessions.HandOffAsync(id);
            await ReloadAsync();
        }, "handoff");
    }

    private async Task ReloadAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var list = await Sessions.GetListByBotAsync(BotId);
            _sessions.Clear();
            _sessions.AddRange(list.Items);
        }, "sessions");
    }
}
