using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.AuditLogging.Dtos;
using SufiChain.SufiPlatform.AuditLogging.Hooshvare;
using SufiChain.SufiPlatform.AuditLogging.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.AuditLogging.Blazor.Pages;

public partial class AuditLogs : AuditLoggingComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadAuditLogs = "load-audit-logs";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected IUserTimeZoneDisplay UserTimeZoneDisplayService { get; set; } = default!;

    private TimeZoneInfo _userZone = UserTimeZoneDisplay.DefaultZone;
    
    private IAuditLogAppService AuditLogAppService => LazyGetRequiredService(ref _auditLogAppService);
    private IAuditLogAppService? _auditLogAppService;

    private SbDataGrid<AuditLogListItemDto>? _gridRef;
    private int _pageIndex = 0;
    private int _pageSize = 20;
    private long _totalCount;

    // Filters
    private DateOnly? _startDate;
    private DateOnly? _endDate;
    private string? _userName;
    private string? _httpMethod;
    private string? _url;
    private int? _minDuration;
    private int? _maxDuration;
    private bool? _hasException;

    private int MinDurationInput
    {
        get => _minDuration ?? 0;
        set => _minDuration = value > 0 ? value : null;
    }

    private int MaxDurationInput
    {
        get => _maxDuration ?? 0;
        set => _maxDuration = value > 0 ? value : null;
    }

    private bool _showDetailModal;
    private Guid? _selectedAuditLogId;

    protected override async Task OnInitializedAsync()
    {
        SetupPageLayout();
        await LoadUserZoneAsync();
        ApplyDefaultRange();
    }

    private async Task LoadUserZoneAsync()
    {
        try
        {
            _userZone = await UserTimeZoneDisplayService.GetAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _userZone = UserTimeZoneDisplay.DefaultZone;
        }
    }

    private void ApplyDefaultRange()
    {
        var today = UserTimeZoneDisplay.Today(DateTime.UtcNow, _userZone);
        _startDate = today.AddDays(-30);
        _endDate = today;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        
        if (firstRender)
        {
            await ExecuteWithLoadingAsync(
                () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
                LoadingKeys.LoadAuditLogs);
        }
    }

    private void SetupPageLayout()
    {
        PageLayout.Title = L["AuditLogs"];
        // Breadcrumbs are auto-generated from menu hierarchy by the layout
    }

    /// <summary>
    /// Server-side data provider for the audit log grid.
    /// Uses SbDataRequest for pagination; applies component filter state.
    /// </summary>
    private async Task<SbDataResponse<AuditLogListItemDto>> LoadAuditLogsDataAsync(SbDataRequest request)
    {
        var input = new GetAuditLogListInput
        {
            StartTime = _startDate is { } start ? UserTimeZoneDisplay.WallStartToUtc(start, _userZone) : null,
            EndTime = _endDate is { } end ? UserTimeZoneDisplay.WallEndToUtc(end, _userZone) : null,
            UserName = request.GetFilterValue("UserName") ?? (string.IsNullOrWhiteSpace(_userName) ? null : _userName),
            HttpMethod = _httpMethod,
            Url = request.GetFilterValue("Url") ?? (string.IsNullOrWhiteSpace(_url) ? null : _url),
            ClientIpAddress = request.GetFilterValue("ClientIpAddress"),
            MinExecutionDuration = _minDuration,
            MaxExecutionDuration = _maxDuration,
            HasException = _hasException,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            MaxResultCount = request.PageSize,
            Sorting = "ExecutionTime DESC"
        };

        var result = await AuditLogAppService.GetListAsync(input);
        _totalCount = result.TotalCount;
        return new SbDataResponse<AuditLogListItemDto>(result.Items, result.TotalCount);
    }

    private async Task OnPageIndexChangedAsync(int pageIndex)
    {
        _pageIndex = pageIndex;
    }

    private async Task OnPageSizeChangedAsync(int pageSize)
    {
        _pageSize = pageSize;
        _pageIndex = 0;
    }

    private async Task ApplyFiltersAsync()
    {
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadAuditLogs);
    }

    private async Task ClearFiltersAsync()
    {
        ApplyDefaultRange();
        _userName = null;
        _httpMethod = null;
        _url = null;
        _minDuration = null;
        _maxDuration = null;
        _hasException = null;
        _pageIndex = 0;
        await ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadAuditLogs);
    }

    private void ShowDetailModal(AuditLogListItemDto auditLog)
    {
        _selectedAuditLogId = auditLog.Id;
        _showDetailModal = true;
    }

    private SbColor GetStatusColor(int? statusCode)
    {
        return statusCode switch
        {
            >= 200 and < 300 => SbColor.Success,
            >= 300 and < 400 => SbColor.Info,
            >= 400 and < 500 => SbColor.Warning,
            >= 500 => SbColor.Danger,
            _ => SbColor.Default
        };
    }

    private SbColor GetMethodColor(string? method)
    {
        return method?.ToUpper() switch
        {
            "GET" => SbColor.Info,
            "POST" => SbColor.Success,
            "PUT" => SbColor.Warning,
            "DELETE" => SbColor.Danger,
            "PATCH" => SbColor.Primary,
            _ => SbColor.Default
        };
    }

    private IReadOnlyDictionary<string, string> BuildHooshvareContext()
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_selectedAuditLogId.HasValue)
        {
            context[AuditInvestigatorHooshvareKeys.Context.AuditLogId] = _selectedAuditLogId.Value.ToString();
        }

        if (_startDate.HasValue)
        {
            context[AuditInvestigatorHooshvareKeys.Context.FromUtc] = UserTimeZoneDisplay.WallStartToUtc(_startDate.Value, _userZone).ToString("o");
        }

        if (_endDate.HasValue)
        {
            context[AuditInvestigatorHooshvareKeys.Context.ToUtc] = UserTimeZoneDisplay.WallEndToUtc(_endDate.Value, _userZone).ToString("o");
        }

        return context;
    }
}
