using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Features;
using Volo.Abp.Features;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

[AllowAnonymous]
public class PublicAnalyticsAppService : SufiApplicationService, IPublicAnalyticsAppService
{
    protected IAnalyticsEventRepository Repository { get; }

    public PublicAnalyticsAppService(IAnalyticsEventRepository repository)
    {
        Repository = repository;
        LocalizationResource = typeof(SufiCMSResource);
    }

    public virtual async Task CaptureAsync(CaptureAnalyticsEventDto input)
    {
        if (!await FeatureChecker.IsEnabledAsync(CMSFeatures.EnableAnalytics))
        {
            return;
        }

        AnalyticsCaptureRules.Prepare(
            input,
            L[CMSErrorCodes.AnalyticsEventRequired],
            L[CMSErrorCodes.AnalyticsEventInvalid]);

        var analyticsEvent = new AnalyticsEvent(
            GuidGenerator.Create(),
            input.Route,
            input.Type,
            Clock.Now,
            CurrentTenant.Id,
            input.PageId,
            input.TrackKey,
            input.ScrollDepth,
            input.Culture,
            input.Referrer,
            input.SessionKey);

        await Repository.InsertAsync(analyticsEvent, autoSave: true);
    }
}

public static class AnalyticsCaptureRules
{
    public static void Prepare(
        CaptureAnalyticsEventDto input,
        string? requiredMessage = null,
        string? invalidMessage = null)
    {
        if (input == null)
        {
            throw new AbpValidationException(requiredMessage ?? "The analytics event is required.");
        }

        input.Route = input.Route?.Trim() ?? string.Empty;
        input.TrackKey = TrimToNull(input.TrackKey);
        input.Culture = TrimToNull(input.Culture);
        input.Referrer = TrimToNull(input.Referrer);
        input.SessionKey = TrimToNull(input.SessionKey);
        if (input.PageId == Guid.Empty)
        {
            input.PageId = null;
        }

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        if (results.Count > 0)
        {
            throw new AbpValidationException(invalidMessage ?? "The analytics event is invalid.", results);
        }
    }

    private static string? TrimToNull(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}

[Authorize(CMSPermissions.Analytics.Default)]
public class AnalyticsAppService : SufiApplicationService, IAnalyticsAppService
{
    protected IAnalyticsEventRepository Repository { get; }

    public AnalyticsAppService(IAnalyticsEventRepository repository)
    {
        Repository = repository;
        LocalizationResource = typeof(SufiCMSResource);
    }

    public virtual async Task<AnalyticsDashboardDto> GetDashboardAsync(GetAnalyticsDashboardInput input)
    {
        var events = await Repository.GetListAsync(input.From, input.To, input.Route, CurrentTenant.Id);
        var topCount = input.MaxResultCount <= 0 ? 10 : input.MaxResultCount;

        return new AnalyticsDashboardDto
        {
            TotalViews = events.LongCount(x => x.Type == AnalyticsEventType.View),
            TotalClicks = events.LongCount(x => x.Type == AnalyticsEventType.Click),
            TotalScrolls = events.LongCount(x => x.Type == AnalyticsEventType.Scroll),
            Timeline = events
                .GroupBy(x => x.OccurredAt.Date)
                .OrderBy(x => x.Key)
                .Select(x => new AnalyticsMetricPointDto
                {
                    PeriodStart = x.Key,
                    Views = x.LongCount(y => y.Type == AnalyticsEventType.View),
                    Clicks = x.LongCount(y => y.Type == AnalyticsEventType.Click),
                    Scrolls = x.LongCount(y => y.Type == AnalyticsEventType.Scroll)
                })
                .ToList(),
            TopPages = events
                .GroupBy(x => new { x.PageId, x.Route })
                .Select(x => new AnalyticsPageSummaryDto
                {
                    PageId = x.Key.PageId,
                    Route = x.Key.Route,
                    Views = x.LongCount(y => y.Type == AnalyticsEventType.View),
                    Clicks = x.LongCount(y => y.Type == AnalyticsEventType.Click),
                    Scrolls = x.LongCount(y => y.Type == AnalyticsEventType.Scroll)
                })
                .OrderByDescending(x => x.Views)
                .ThenByDescending(x => x.Clicks)
                .Take(topCount)
                .ToList()
        };
    }
}
