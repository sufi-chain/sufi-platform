using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Analytics;

public class AnalyticsEvent : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid? PageId { get; protected set; }
    public string Route { get; protected set; } = string.Empty;
    public AnalyticsEventType Type { get; protected set; }

    /// <summary>Section (<c>data-cms-section</c>) or element tracking key.</summary>
    public string? TrackKey { get; protected set; }
    public int? ScrollDepth { get; protected set; }
    public string? Culture { get; protected set; }
    public string? Referrer { get; protected set; }
    public string? SessionKey { get; protected set; }
    public DateTime OccurredAt { get; protected set; }

    protected AnalyticsEvent() { }

    public AnalyticsEvent(
        Guid id,
        string route,
        AnalyticsEventType type,
        DateTime occurredAt,
        Guid? tenantId = null,
        Guid? pageId = null,
        string? trackKey = null,
        int? scrollDepth = null,
        string? culture = null,
        string? referrer = null,
        string? sessionKey = null) : base(id)
    {
        TenantId = tenantId;
        PageId = pageId;
        Route = NormalizeRoute(Check.NotNullOrWhiteSpace(route, nameof(route), CMSConsts.MaxRouteLength));
        Type = type;
        OccurredAt = occurredAt;
        TrackKey = Check.Length(trackKey?.Trim(), nameof(trackKey), CMSConsts.MaxAnalyticsTrackKeyLength);
        ScrollDepth = scrollDepth;
        Culture = culture?.Trim();
        Referrer = Check.Length(referrer?.Trim(), nameof(referrer), CMSConsts.MaxAnalyticsReferrerLength);
        SessionKey = Check.Length(sessionKey?.Trim(), nameof(sessionKey), CMSConsts.MaxAnalyticsSessionKeyLength);
    }

    protected virtual string NormalizeRoute(string route) => route.StartsWith('/') ? route : "/" + route;
}
