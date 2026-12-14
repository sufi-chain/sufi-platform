using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Permissions;
using SufiChain.SufiPlatform.SufiAI.Features;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Authorization;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiBlazor.Utilities.DateUtils;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;

public partial class UsageAnalytics : AIComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadWorkspaces = "load-workspaces";
        public const string LoadStatistics = "load-statistics";
        public const string LoadUsageLogs = "load-usage-logs";
    }

    private IAIAppService AIAppService => LazyGetRequiredService(ref _aiAppService);
    private IAIAppService? _aiAppService;

    [Microsoft.AspNetCore.Components.Inject]
    protected Volo.Abp.Features.IFeatureChecker FeatureChecker { get; set; } = default!;

    /// <summary>sufi-chain#411: true when AI or usage analytics is off; the page shows a notice instead of a load error.</summary>
    private bool _featureDisabled;

    private List<WorkspaceDto> _workspaces = new();
    private bool _workspacesResolved;
    private bool _workspacesFailed;
    private Guid? _selectedWorkspaceId;
    private UsageStatisticsDto? _statistics;
    private bool _statisticsFailed;
    private bool _logsFailed;
    private List<AIUsageLogDto> _usageLogs = new();
    private List<WorkspaceGuardrailStatusDto> _guardrailStatus = new();
    private string _routeFilter = AllRoutesFilter;

    private const string AllRoutesFilter = "all";
    private const string UnattributedRouteFilter = "unattributed";

    private SbDateRange? _dateRange = new(DateOnly.FromDateTime(DateTime.Now.AddDays(-30)), DateOnly.FromDateTime(DateTime.Now));

    protected override void OnInitialized()
    {
        LoadingStates[LoadingKeys.LoadWorkspaces] = true;
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        if (!await FeatureChecker.IsEnabledAsync(SufiAIFeatures.Enable)
            || !await FeatureChecker.IsEnabledAsync(SufiAIFeatures.UsageAnalytics))
        {
            _featureDisabled = true;
            LoadingStates.TryRemove(LoadingKeys.LoadWorkspaces, out _);
            return;
        }

        await LoadWorkspacesAsync();
    }

    private Task LoadWorkspacesAsync()
    {
        _workspacesFailed = false;
        if (_workspaces.Count == 0)
        {
            _workspacesResolved = false;
        }

        return ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _workspaces = await WorkspaceAppService.GetLookupAsync();
                _workspacesFailed = false;

                if (_workspaces.Any() && !_selectedWorkspaceId.HasValue)
                {
                    _selectedWorkspaceId = _workspaces.First().Id;
                    await LoadDataAsync();
                }
            }
            catch (Exception exception) when (exception is not AbpAuthorizationException)
            {
                _workspacesFailed = true;
                Logger.LogWarning(exception, "AI workspaces could not be loaded.");
            }
            finally
            {
                _workspacesResolved = true;
            }
        }, LoadingKeys.LoadWorkspaces);
    }

    private async Task OnWorkspaceChangedAsync(Guid? workspaceId)
    {
        _selectedWorkspaceId = workspaceId;
        _routeFilter = AllRoutesFilter;
        _statistics = null;
        _statisticsFailed = false;
        _logsFailed = false;
        _usageLogs.Clear();
        _guardrailStatus.Clear();
        if (_selectedWorkspaceId.HasValue)
        {
            await LoadDataAsync();
        }
    }

    private Task RetryAnalyticsAsync() => _workspacesFailed ? LoadWorkspacesAsync() : LoadDataAsync();

    private async Task RefreshDataAsync()
    {
        if (_selectedWorkspaceId.HasValue)
        {
            await LoadDataAsync();
        }
    }

    private async Task OnDateRangeChangedAsync(SbDateRange? dateRange)
    {
        _dateRange = dateRange;

        if (_selectedWorkspaceId.HasValue)
        {
            await LoadDataAsync();
        }
    }

    private async Task LoadDataAsync()
    {
        if (!_selectedWorkspaceId.HasValue) return;

        var startDate = _dateRange?.Start?.ToDateTime(TimeOnly.MinValue);
        var endDate = _dateRange?.End?.ToDateTime(TimeOnly.MaxValue);

        _statisticsFailed = false;
        _logsFailed = false;
        LoadingStates[LoadingKeys.LoadUsageLogs] = true;
        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                _statistics = await AIAppService.GetUsageStatisticsAsync(_selectedWorkspaceId.Value, startDate, endDate);
            }
            catch (Exception exception) when (exception is not AbpAuthorizationException)
            {
                _statisticsFailed = true;
                LoadingStates.TryRemove(LoadingKeys.LoadUsageLogs, out _);
                Logger.LogWarning(exception, "AI usage statistics could not be loaded.");
            }
        }, LoadingKeys.LoadStatistics);

        if (_statisticsFailed || !_selectedWorkspaceId.HasValue)
        {
            LoadingStates.TryRemove(LoadingKeys.LoadUsageLogs, out _);
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                var logs = await AIAppService.GetUsageLogsAsync(_selectedWorkspaceId.Value, startDate, endDate);
                _usageLogs = logs.OrderByDescending(x => x.CreationTime).Take(100).ToList();
                _logsFailed = false;
            }
            catch (Exception exception) when (exception is not AbpAuthorizationException)
            {
                _logsFailed = true;
                Logger.LogWarning(exception, "AI usage logs could not be loaded.");
            }
        }, LoadingKeys.LoadUsageLogs);

        try
        {
            _guardrailStatus = await WorkspaceAppService.GetGuardrailStatusAsync(_selectedWorkspaceId.Value);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "AI guardrail status could not be loaded.");
        }
    }

    private static double GetGuardrailPercent(WorkspaceGuardrailStatusDto status)
    {
        if (status.LimitUsd <= 0)
        {
            return status.IsExceeded ? 100 : 0;
        }

        return Math.Min(100, Math.Max(0, (double)(status.UsedUsd / status.LimitUsd) * 100));
    }

    private string GetSuccessRate()
    {
        if (_statistics == null || _statistics.TotalRequests == 0)
        {
            return "0.0";
        }

        var rate = (_statistics.SuccessfulRequests / (double)_statistics.TotalRequests) * 100;
        return rate.ToString("F1");
    }

    private double GetPercentage(int value, int total)
    {
        if (total == 0) return 0;
        return (value / (double)total) * 100;
    }

    private double GetPercentage(double value, double total)
    {
        if (total == 0) return 0;
        return (value / total) * 100;
    }

    private IEnumerable<UsageByRouteDto> FilteredCostByRoute
    {
        get
        {
            if (_statistics == null)
            {
                return Array.Empty<UsageByRouteDto>();
            }

            return _statistics.CostByRoute.Where(MatchesRouteFilter);
        }
    }

    private IReadOnlyList<AIUsageLogDto> VisibleUsageLogs =>
        _usageLogs.Where(MatchesLogFilter).ToList();

    private Task OnRouteFilterChangedAsync(string value)
    {
        _routeFilter = string.IsNullOrWhiteSpace(value) ? AllRoutesFilter : value;
        return Task.CompletedTask;
    }

    private bool MatchesRouteFilter(UsageByRouteDto route)
    {
        if (_routeFilter == AllRoutesFilter)
        {
            return true;
        }

        if (_routeFilter == UnattributedRouteFilter)
        {
            return route.IsUnattributed;
        }

        return route.ModelConfigurationId.HasValue
            && string.Equals(route.ModelConfigurationId.Value.ToString(), _routeFilter, StringComparison.OrdinalIgnoreCase);
    }

    private bool MatchesLogFilter(AIUsageLogDto log)
    {
        if (_routeFilter == AllRoutesFilter)
        {
            return true;
        }

        if (_routeFilter == UnattributedRouteFilter)
        {
            return !log.ModelConfigurationId.HasValue;
        }

        return log.ModelConfigurationId.HasValue
            && string.Equals(log.ModelConfigurationId.Value.ToString(), _routeFilter, StringComparison.OrdinalIgnoreCase);
    }

    private string FormatRouteLabel(UsageByRouteDto route)
    {
        return route.IsUnattributed
            ? L["UnattributedRoute"]
            : (string.IsNullOrWhiteSpace(route.DisplayName) ? route.ModelId : route.DisplayName);
    }

    private string FormatLogRouteName(AIUsageLogDto log)
    {
        if (!log.ModelConfigurationId.HasValue)
        {
            return L["UnattributedRoute"];
        }

        return string.IsNullOrWhiteSpace(log.RouteDisplayName) ? log.ModelId : log.RouteDisplayName;
    }

    private IReadOnlyList<SbFilterOption> StatusFilters =>
        UsageStatusFilter.Options(key => L[key].Value);

    private IReadOnlyList<SbFilterOption> CapabilityFilters =>
        Enum.GetValues<AICapabilityType>()
            .Select(item => new SbFilterOption(item.ToString(), FormatCapability(item)))
            .ToArray();

    private string FormatCapability(AICapabilityType capabilityType)
    {
        var key = AiUsageErrorText.CapabilityKey(capabilityType);
        var localized = L[key];
        return localized.ResourceNotFound || string.Equals(localized.Value, key, StringComparison.Ordinal)
            ? key
            : localized.Value;
    }

    private string FormatUsageError(AIUsageLogDto log)
    {
        var text = FormatUsageErrorMessage(log.ErrorMessage);
        return AiUsageErrorText.FillNamed(text, FormatCapability(log.CapabilityType), log.ModelId);
    }

    private string FormatUsageErrorMessage(string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage)
            || errorMessage.StartsWith("Exception of type '", StringComparison.Ordinal))
        {
            return L["UnknownError"];
        }

        if (AiUsageErrorText.IsUnfilledProviderStatus(errorMessage))
        {
            return LocalizedProviderFailure();
        }

        var localized = L[errorMessage];
        if (!localized.ResourceNotFound && !string.Equals(localized.Value, errorMessage, StringComparison.Ordinal))
        {
            return AiUsageErrorText.IsUnfilledProviderStatus(localized.Value)
                ? LocalizedProviderFailure()
                : localized.Value;
        }

        return errorMessage;
    }

    private string LocalizedProviderFailure()
    {
        var brief = L[AIErrorCodes.ProviderRequestFailedBrief];
        return brief.ResourceNotFound || string.Equals(brief.Value, AIErrorCodes.ProviderRequestFailedBrief, StringComparison.Ordinal)
            ? L["UnknownError"]
            : brief.Value;
    }

    private static string GetModelConfigurationsUrl(Guid workspaceId) =>
        $"/panel/admin/ai/workspaces/{workspaceId}/model-configurations";
}
