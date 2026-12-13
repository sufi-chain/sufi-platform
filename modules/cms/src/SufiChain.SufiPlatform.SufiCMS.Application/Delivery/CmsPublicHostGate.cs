using SufiChain.SufiPlatform.SufiCMS;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public class CmsPublicHostGate : ICmsPublicHostGate, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ISettingProvider _settings;
    private readonly ITenantDomainStore _domains;
    private readonly IDistributedCache<CmsPublicHostMapCacheItem> _cache;
    private readonly CmsPublicHostOptions _options;

    public CmsPublicHostGate(
        ICurrentTenant currentTenant,
        ISettingProvider settings,
        ITenantDomainStore domains,
        IDistributedCache<CmsPublicHostMapCacheItem> cache,
        IOptions<CmsPublicHostOptions> options)
    {
        _currentTenant = currentTenant;
        _settings = settings;
        _domains = domains;
        _cache = cache;
        _options = options.Value;
    }

    public virtual async Task<CmsPublicHostHold> OpenAsync(string? host)
    {
        var enabled = await IsEnabledAsync();
        if (!enabled)
        {
            return new CmsPublicHostHold(
                CmsPublicHostDirectory.Resolve(false, host, _options.BaseDomain, _options.StageHost, _options.Scheme, Array.Empty<CmsPublicHostTenantRecord>(), _options.MainHost),
                reject: false,
                scope: null);
        }

        var decision = CmsPublicHostDirectory.Resolve(
            true,
            host,
            _options.BaseDomain,
            _options.StageHost,
            _options.Scheme,
            await LoadRecordsAsync(),
            _options.MainHost);
        if (CmsPublicHostDirectory.ShouldReject(decision))
        {
            return new CmsPublicHostHold(decision, reject: true, scope: null);
        }

        return new CmsPublicHostHold(decision, reject: false, scope: null);
    }

    public virtual async Task<CmsPublicHostHold> OpenAssetAsync(string? host)
    {
        var hold = await OpenAsync(host);
        if (hold.Reject || hold.Decision.Kind == CmsPublicHostDecisionKind.Tenant)
        {
            return hold;
        }

        hold.Dispose();
        return new CmsPublicHostHold(hold.Decision, reject: false, scope: null, clearTenant: true);
    }

    public virtual Task InvalidateAsync() => _cache.RemoveAsync(CmsPublicHostMapCacheItem.Key);

    protected virtual async Task<bool> IsEnabledAsync()
    {
        using (_currentTenant.Change(null))
        {
            var value = await _settings.GetOrNullAsync(CMSSettings.PublicHostTenantSites);
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }
    }

    protected virtual async Task<IReadOnlyList<CmsPublicHostTenantRecord>> LoadRecordsAsync()
    {
        if (_options.MapCacheSeconds > 0)
        {
            var cached = await _cache.GetAsync(CmsPublicHostMapCacheItem.Key);
            if (cached != null)
            {
                return cached.ToRecords();
            }
        }

        // Same host index PanelHost uses for app.{domain}. Verified custom domains live on the
        // tenant aggregate in the host database, including tenants whose CMS database is separate.
        var listed = await _domains.ListPublicHostsAsync();
        var records = listed.Select(tenant => new CmsPublicHostTenantRecord
        {
            Id = tenant.TenantId,
            Label = CmsPublicHostDirectory.TenantLabel(tenant.PrimarySubdomain, tenant.NormalizedName),
            VerifiedHosts = tenant.CustomHosts
                .Select(CmsPublicHosts.Normalize)
                .Where(host => !string.IsNullOrEmpty(host))
                .Select(host => host!)
                .Distinct(StringComparer.Ordinal)
                .ToList()
        }).ToList();

        if (_options.MapCacheSeconds > 0)
        {
            await _cache.SetAsync(
                CmsPublicHostMapCacheItem.Key,
                CmsPublicHostMapCacheItem.From(records),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_options.MapCacheSeconds)
                });
        }

        return records;
    }
}
