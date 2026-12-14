using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Templates.Default)]
public partial class MessageTemplates : SufiComComponentBase
{
    protected static class LoadingKeys
    {
        public const string Load = "load-templates";
        public const string Customize = "customize-template";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IMessageTemplateAppService TemplateAppService { get; set; } = default!;
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;

    private SbDataGrid<MessageTemplateListDto>? _gridRef;
    private List<MessageTemplateListDto> _templates = new();
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;
    private bool _filtersReady;

    private string _selectedTab = "all";
    private MessageChannel? _filterChannel;
    private MessageChannel? _appliedChannel;
    private string? _filterCulture;
    private string? _appliedCulture;
    private string? _filterSearch;
    private string? _appliedSearch;
    private List<string> _availableCultures = new();

    private bool _canCreate;
    private bool _canEdit;
    private bool _canDelete;

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Templates"];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await SetPermissionsAsync();
            await LoadAvailableCulturesAsync();
            _filtersReady = true;
            await ApplyFiltersAsync();
        }
    }

    private async Task LoadAvailableCulturesAsync()
    {
        _availableCultures = await TemplateAppService.GetDistinctCulturesAsync();
        InitializeCultureFilterFromCurrentCulture();
    }

    private void InitializeCultureFilterFromCurrentCulture()
    {
        var currentCulture = CultureInfo.CurrentUICulture.Name;
        var twoLetterCulture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        var match = _availableCultures.FirstOrDefault(culture =>
                string.Equals(culture, currentCulture, StringComparison.OrdinalIgnoreCase))
            ?? _availableCultures.FirstOrDefault(culture =>
                string.Equals(culture, twoLetterCulture, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            return;
        }

        _filterCulture = match;
        _appliedCulture = match;
    }

    private async Task SetPermissionsAsync()
    {
        _canCreate = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.Create);
        _canEdit = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.Edit);
        _canDelete = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.Delete);
    }

    private Task LoadTemplatesAsync() => RefreshGridAsync();

    private Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.Load);
    }

    private async Task<SbDataResponse<MessageTemplateListDto>> LoadTemplateGridItemsAsync(SbDataRequest request)
    {
        if (!_filtersReady)
        {
            return new SbDataResponse<MessageTemplateListDto>([], 0);
        }

        _pageIndex = request.PageIndex;
        _pageSize = request.PageSize;

        await LoadTemplatesPageAsync(_pageIndex, _pageSize, request.GetFilterValue("TemplateKey", "Culture"));

        return new SbDataResponse<MessageTemplateListDto>(_templates, _totalCount);
    }

    private async Task LoadTemplatesPageAsync(int pageIndex, int pageSize, string? searchKeyword = null)
    {
        var input = new GetMessageTemplatesInput
        {
            MaxResultCount = pageSize,
            SkipCount = pageIndex * pageSize,
            Channel = _appliedChannel,
            Culture = _appliedCulture,
            SearchKeyword = searchKeyword ?? _appliedSearch,
            IsSystem = _selectedTab switch
            {
                "system" => true,
                "custom" => false,
                _ => null
            }
        };

        var result = await TemplateAppService.GetListAsync(input);
        _templates = result.Items.ToList();
        _totalCount = result.TotalCount;
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private async Task OnTabChangedAsync(string tab)
    {
        _selectedTab = tab;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private async Task ApplyFiltersAsync()
    {
        _appliedSearch = _filterSearch;
        _appliedCulture = _filterCulture;
        _appliedChannel = _filterChannel;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private async Task ClearFiltersAsync()
    {
        _filterSearch = null;
        _filterCulture = null;
        _filterChannel = null;
        _appliedSearch = null;
        _appliedCulture = null;
        _appliedChannel = null;
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private async Task HandleFilterKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            await ApplyFiltersAsync();
        }
    }

    private Task NavigateToCreateAsync()
    {
        NavigationManager.NavigateTo("/panel/admin/communications/providers/templates/create");
        return Task.CompletedTask;
    }

    private Task NavigateToEditAsync(Guid templateId)
    {
        NavigationManager.NavigateTo($"/panel/admin/communications/providers/templates/{templateId:D}/edit");
        return Task.CompletedTask;
    }

    private async Task CustomizeTemplateAsync(MessageTemplateListDto template)
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var customized = await TemplateAppService.CustomizeAsync(template.Id);
            await Notify.SuccessAsync(L["Message:TemplateCustomized"]);
            await RefreshGridAsync();
            NavigationManager.NavigateTo($"/panel/admin/communications/providers/templates/{customized.Id:D}/edit");
        }, LoadingKeys.Customize);
    }

    private async Task DeleteTemplateAsync(MessageTemplateListDto template)
    {
        if (!await Message.ConfirmAsync(L["DeleteTemplate"]))
        {
            return;
        }

        await TemplateAppService.DeleteAsync(template.Id);
        await Notify.SuccessAsync(L["Message:TemplateDeleted"]);
        await LoadAvailableCulturesAsync();
        await LoadTemplatesPageAsync(_pageIndex, _pageSize, _appliedSearch);
        await RefreshGridAsync();
    }
}
