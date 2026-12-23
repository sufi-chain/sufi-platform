using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SufiChain.SufiPlatform.SufiCom.Blazor.Public.Components.Shared;
using SufiChain.SufiPlatform.SufiCom.Communication;
using MsgType = SufiChain.SufiPlatform.SufiCom.Communication.MessageType;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

[Authorize(SufiComPermissions.Admin.Logs.View)]
public partial class MessageLogs : SufiComComponentBase
{
    protected static class LoadingKeys
    {
        public const string LoadLogs = "load-logs";
        public const string LoadDetails = "load-details";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IMessageLogAppService LogAppService { get; set; } = default!;

    private SbDataGrid<MessageLogDto>? _gridRef;
    private int _pageIndex;
    private int _pageSize = 20;
    private long _totalCount;

    private GetMessageLogsInput _filter = new();
    private MsgType? _selectedMessageType;
    private string _selectedTab = "all";

    private bool _showDetailsDialog;
    private MessageLogDto? _selectedLog;

    private bool _canViewAllTenants;
    private bool _canViewDetails;

    private string? TenantIdFilter
    {
        get => _filter.TenantId?.ToString();
        set => _filter.TenantId = string.IsNullOrWhiteSpace(value) ? null : Guid.TryParse(value, out var guid) ? guid : null;
    }

    protected override void OnInitialized()
    {
        PageLayout.Title = L["MessageLogs"];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await SetPermissionsAsync();
            await RefreshGridAsync();
        }
    }

    private async Task SetPermissionsAsync()
    {
        _canViewAllTenants = CurrentTenant.Id == null
            && await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Logs.View);
        _canViewDetails = await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Logs.ViewDetails)
            || await AuthorizationService.IsGrantedAsync(SufiComPermissions.Logs.ViewDetails);
    }

    private async Task<SbDataResponse<MessageLogDto>> LoadLogsDataAsync(SbDataRequest request)
    {
        _filter.SkipCount = Math.Max(0, request.PageIndex * request.PageSize);
        _filter.MaxResultCount = request.PageSize;
        _filter.MessageType = _selectedMessageType;
        var phone = request.GetFilterValue("Phone");
        var providerCode = request.GetFilterValue("ProviderCode");
        var savedPhone = _filter.Phone;
        var savedProvider = _filter.ProviderCode;
        if (phone is not null)
        {
            _filter.Phone = phone;
        }
        if (providerCode is not null)
        {
            _filter.ProviderCode = providerCode;
        }

        try
        {
            var result = await LogAppService.GetListAsync(_filter);
            _totalCount = result.TotalCount;
            return new SbDataResponse<MessageLogDto>(result.Items, result.TotalCount);
        }
        finally
        {
            _filter.Phone = savedPhone;
            _filter.ProviderCode = savedProvider;
        }
    }

    private Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadLogs);
    }

    private Task LoadLogsAsync() => RefreshGridAsync();

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
        await RefreshGridAsync();
    }

    private async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private async Task ClearFiltersAsync()
    {
        _filter = new GetMessageLogsInput();
        _selectedMessageType = null;
        _selectedTab = "all";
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

    private async Task OnTabChangedAsync(string tab)
    {
        _selectedTab = tab;
        _selectedMessageType = tab switch
        {
            "sms" => MsgType.Sms,
            "voice" => MsgType.Voice,
            "email" => MsgType.Email,
            "inapp" => MsgType.InApp,
            _ => null
        };
        _pageIndex = 0;
        await RefreshGridAsync();
    }

    private Task ViewDetailsAsync(MessageLogDto log) => ExecuteWithLoadingAsync(async () =>
    {
        _selectedLog = await LogAppService.GetAsync(log.Id, log.MessageType);
        _showDetailsDialog = true;
    }, LoadingKeys.LoadDetails);

    private void CloseDetailsDialog()
    {
        _showDetailsDialog = false;
        _selectedLog = null;
    }

    private static string TruncateContent(string content, int maxLength = 50)
    {
        if (string.IsNullOrEmpty(content))
        {
            return string.Empty;
        }

        return content.Length <= maxLength ? content : content[..maxLength] + "...";
    }
}
