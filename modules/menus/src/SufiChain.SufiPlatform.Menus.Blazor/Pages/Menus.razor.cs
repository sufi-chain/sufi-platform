using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.Menus.Menus;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.Menus.Blazor.Pages;

public partial class Menus : MenusComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadMenus = "load-menus";
        public const string DeleteMenu = "delete-menu";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private IMenuAppService MenuAppService => LazyGetRequiredService(ref _menuAppService);
    private IMenuAppService? _menuAppService;

    private SbDataGrid<MenuListDto>? _gridRef;
    private string? _keyword;
    private CancellationTokenSource? _keywordDebounce;
    private int _pageIndex = 0;
    private int _pageSize = 10;
    private long _totalCount;

    private bool _showInitialSkeleton = true;

    private bool _showCreateModal;
    private bool _showEditModal;
    private MenuDto? _selectedMenu;

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Menus"];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await RefreshGridAsync();
            _showInitialSkeleton = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task<SbDataResponse<MenuListDto>> LoadMenusDataAsync(SbDataRequest request)
    {
        var result = await MenuAppService.GetListAsync(new GetMenusInput
        {
            Keyword = request.GetFilterValue("Name") ?? _keyword,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize
        });

        _totalCount = result.TotalCount;
        return new SbDataResponse<MenuListDto>(result.Items, result.TotalCount);
    }

    private Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadMenus);
    }

    private async Task OnKeywordChangedAsync()
    {
        _keywordDebounce?.Cancel();
        _keywordDebounce?.Dispose();
        _keywordDebounce = new CancellationTokenSource();
        var token = _keywordDebounce.Token;
        try
        {
            await Task.Delay(300, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        _pageIndex = 0;
        await (_gridRef?.RefreshFromFirstPageAsync() ?? Task.CompletedTask);
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    private void ShowCreateModal()
    {
        _showCreateModal = true;
    }

    private async Task ShowEditModal(MenuListDto menu)
    {
        var full = await MenuAppService.GetAsync(menu.Id);
        _selectedMenu = full;
        _showEditModal = true;
    }

    private void GoToItems(MenuListDto menu)
    {
        NavigationManager.NavigateTo($"/panel/admin/menu-management/menus/{menu.Id}/items");
    }

    private void SetCreateOpen(bool open) => _showCreateModal = open;
    private void SetEditOpen(bool open) => _showEditModal = open;

    private async Task OnMenuCreatedAsync()
    {
        _showCreateModal = false;
        await Notify.SuccessAsync(L["MenuCreatedSuccessfully"]);
        await RefreshGridAsync();
    }

    private async Task OnMenuUpdatedAsync()
    {
        _showEditModal = false;
        await Notify.SuccessAsync(L["MenuUpdatedSuccessfully"]);
        await RefreshGridAsync();
    }

    private async Task DeleteMenuAsync(MenuListDto menu)
    {
        if (!await Message.ConfirmAsync(L["DeleteMenuConfirmation", menu.Name]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            await MenuAppService.DeleteAsync(menu.Id);
            await Notify.SuccessAsync(L["MenuDeletedSuccessfully"]);
            await RefreshGridAsync();
        }, LoadingKeys.DeleteMenu);
    }
}
