using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.ShortLinks;

public class ShortUrlClick : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ShortUrlId { get; protected set; }

    public DateTime ClickedAt { get; protected set; }

    public string? UserAgent { get; protected set; }

    public string? IpAddress { get; protected set; }

    public string? Referrer { get; protected set; }

    /// <summary>The 'c' query param (contact token) that accompanied this click, if any.</summary>
    public string? Token { get; protected set; }

    /// <summary>Stable dedup key, e.g. ShortUrlId:Token or ShortUrlId:IpAddress when no token.</summary>
    public string? DedupKey { get; protected set; }

    protected ShortUrlClick()
    {
    }

    public ShortUrlClick(
        Guid id,
        Guid shortUrlId,
        DateTime clickedAt,
        string? userAgent = null,
        string? ipAddress = null,
        string? referrer = null,
        Guid? tenantId = null,
        string? token = null,
        string? dedupKey = null)
        : base(id)
    {
        TenantId = tenantId;
        ShortUrlId = shortUrlId;
        ClickedAt = clickedAt;
        UserAgent = userAgent;
        IpAddress = ipAddress;
        Referrer = referrer;
        Token = token;
        DedupKey = dedupKey;
    }
}
