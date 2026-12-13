using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;

public partial class BotListPage
{
    [Inject]
    protected IBotDefinitionAppService Bots { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    private SbDataGrid<BotDefinitionDto>? _grid;
    private bool _featureDisabled;
    private bool _createOpen;
    private string _name = string.Empty;
    private string _slug = string.Empty;

    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 20;
    protected int TotalCount { get; set; }

    protected async Task<SbDataResponse<BotDefinitionDto>> LoadAsync(SbDataRequest request)
    {
        try
        {
            var result = await Bots.GetListAsync(new GetBotDefinitionsInput
            {
                SkipCount = request.PageIndex * request.PageSize,
                MaxResultCount = request.PageSize
            });
            _featureDisabled = false;
            TotalCount = (int)result.TotalCount;
            PageIndex = request.PageIndex;
            PageSize = request.PageSize;
            return new SbDataResponse<BotDefinitionDto>(result.Items, result.TotalCount);
        }
        catch (BusinessException exception) when (BotListLoad.IsFeatureDisabled(exception.Code))
        {
            _featureDisabled = true;
            TotalCount = 0;
            return new SbDataResponse<BotDefinitionDto>(Array.Empty<BotDefinitionDto>(), 0);
        }
    }

    protected Task RefreshAsync() => _grid?.RefreshDataAsync() ?? Task.CompletedTask;

    protected void OpenCreate() => _createOpen = true;

    protected void CloseCreate() => _createOpen = false;

    protected Task OnCreateOpenChanged(bool open)
    {
        _createOpen = open;
        return Task.CompletedTask;
    }

    protected async Task CreateAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var created = await Bots.CreateAsync(new CreateBotDefinitionInput
            {
                Name = _name.Trim(),
                Slug = _slug.Trim()
            });
            _createOpen = false;
            Navigation.NavigateTo($"/panel/admin/communications/chat-bot/bots/{created.Id}");
        }, "create-bot");
    }

    protected void Go(string url) => Navigation.NavigateTo(url);
}
