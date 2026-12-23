using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics
{
    public class CaptureAnalyticsEventDto : IValidatableObject
    {
        public Guid? PageId { get; set; }

        [Required]
        [StringLength(CMSConsts.MaxRouteLength)]
        public string Route { get; set; } = string.Empty;

        public AnalyticsEventType Type { get; set; }

        [StringLength(CMSConsts.MaxAnalyticsTrackKeyLength)]
        public string? TrackKey { get; set; }

        [Range(0, 100)]
        public int? ScrollDepth { get; set; }

        [StringLength(CMSConsts.MaxCultureLength)]
        public string? Culture { get; set; }

        [StringLength(CMSConsts.MaxAnalyticsReferrerLength)]
        public string? Referrer { get; set; }

        [StringLength(CMSConsts.MaxAnalyticsSessionKeyLength)]
        public string? SessionKey { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Enum.IsDefined(typeof(AnalyticsEventType), Type))
            {
                var localizer = validationContext.GetService(typeof(IStringLocalizer<SufiCMSResource>)) as IStringLocalizer;
                var message = localizer?[CMSErrorCodes.InvalidAnalyticsEventType].Value;
                if (string.IsNullOrWhiteSpace(message) || message == CMSErrorCodes.InvalidAnalyticsEventType)
                {
                    message = "The event type is invalid.";
                }

                yield return new ValidationResult(message, new[] { nameof(Type) });
            }
        }
    }

    public class AnalyticsPageSummaryDto
    {
        public Guid? PageId { get; set; }
        public string Route { get; set; } = string.Empty;
        public long Views { get; set; }
        public long Clicks { get; set; }
        public long Scrolls { get; set; }
    }

    public class AnalyticsMetricPointDto
    {
        public DateTime PeriodStart { get; set; }
        public long Views { get; set; }
        public long Clicks { get; set; }
        public long Scrolls { get; set; }
    }

    public class GetAnalyticsDashboardInput : PagedAndSortedResultRequestDto
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string? Route { get; set; }
    }

    public class AnalyticsDashboardDto
    {
        public long TotalViews { get; set; }
        public long TotalClicks { get; set; }
        public long TotalScrolls { get; set; }
        public List<AnalyticsMetricPointDto> Timeline { get; set; } = new();
        public List<AnalyticsPageSummaryDto> TopPages { get; set; } = new();
    }
}
