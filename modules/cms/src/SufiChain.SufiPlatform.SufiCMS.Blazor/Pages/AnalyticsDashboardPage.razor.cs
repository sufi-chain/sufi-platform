using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Analytics;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

public partial class AnalyticsDashboardPage : CMSComponentBase
{
    [Inject] protected IAnalyticsAppService AnalyticsAppService { get; set; } = default!;

    protected AnalyticsDashboardDto? Dashboard { get; set; }
    protected DateOnly? FilterFrom { get; set; }
    protected DateOnly? FilterTo { get; set; }
    protected string? FilterRoute { get; set; }

    private bool _assistantOpen;

    protected IDictionary<string, string> BuildAssistantContext()
    {
        var context = new Dictionary<string, string>();
        if (FilterFrom is { } from)
        {
            context["from"] = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (FilterTo is { } to)
        {
            context["to"] = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrWhiteSpace(FilterRoute))
        {
            context["route"] = FilterRoute.Trim();
        }

        return context;
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    protected virtual Task ApplyFiltersAsync()
    {
        return LoadAsync();
    }

    protected virtual async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            Dashboard = await AnalyticsAppService.GetDashboardAsync(new GetAnalyticsDashboardInput
            {
                MaxResultCount = 10,
                From = FilterFrom?.ToDateTime(TimeOnly.MinValue),
                To = FilterTo?.ToDateTime(TimeOnly.MaxValue),
                Route = string.IsNullOrWhiteSpace(FilterRoute) ? null : FilterRoute.Trim()
            });
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsLoading = false;
        }
    }
}
