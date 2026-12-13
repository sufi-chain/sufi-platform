using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Public.Components;

public partial class MessageTemplateLookup : SufiComPublicComponentBase
{
    [Parameter]
    public EventCallback<string> OnTemplateSelected { get; set; }

    [Parameter]
    public MessageChannel? DefaultChannel { get; set; }

    [Parameter]
    public string? DefaultCulture { get; set; }

    [Parameter]
    public string? CurrentTemplateKey { get; set; }

    [Inject]
    protected IMessageTemplateAppService TemplateAppService { get; set; } = default!;

    private SbDataGrid<MessageTemplateLookupDto>? _gridRef;
    private int _totalCount;
    private int _pageSize = 10;
    private int _pageIndex;

    private bool _showDialog;
    private MessageChannel? _filterChannel;
    private string? _filterCulture;
    private string? _filterSearch;

    private MessageTemplateLookupDto? _selectedTemplate;
    private HashSet<string> _selectedKeys = new();

    public virtual async Task OpenAsync()
    {
        _selectedTemplate = null;
        _selectedKeys = new HashSet<string>();
        _filterChannel = DefaultChannel;
        _filterCulture = DefaultCulture;
        _filterSearch = null;
        _pageIndex = 0;
        _showDialog = true;
        await RefreshGridAsync();
    }

    public virtual Task CloseAsync()
    {
        _showDialog = false;
        return Task.CompletedTask;
    }

    private async Task<SbDataResponse<MessageTemplateLookupDto>> LoadTemplatesDataAsync(SbDataRequest request)
    {
        var result = await TemplateAppService.GetLookupListAsync(new GetTemplatesForLookupInput
        {
            MaxResultCount = request.PageSize,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            Channel = _filterChannel,
            Culture = _filterCulture,
            SearchKeyword = _filterSearch
        });

        _totalCount = (int)result.TotalCount;
        return new SbDataResponse<MessageTemplateLookupDto>(result.Items, result.TotalCount);
    }

    private Task RefreshGridAsync()
    {
        return _gridRef?.RefreshDataAsync() ?? Task.CompletedTask;
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    private Task OnRowClickedAsync(MessageTemplateLookupDto item)
    {
        _selectedTemplate = item;
        _selectedKeys = new HashSet<string> { item.Id.ToString() };
        return Task.CompletedTask;
    }

    private Task OnSelectedKeysChangedAsync(IReadOnlySet<string> keys)
    {
        _selectedKeys = keys.ToHashSet();
        var selectedId = keys.FirstOrDefault();
        _selectedTemplate = string.IsNullOrEmpty(selectedId) || _selectedTemplate?.Id.ToString() == selectedId
            ? _selectedTemplate
            : null;
        return Task.CompletedTask;
    }

    private async Task ConfirmAsync()
    {
        if (_selectedTemplate == null)
        {
            return;
        }

        await OnTemplateSelected.InvokeAsync(_selectedTemplate.TemplateKey);
        await CloseAsync();
    }
}
