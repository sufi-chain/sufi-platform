using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

[IgnoreMultiTenancy]

public class CmsPublicHostMapCacheItem
{
    public const string Key = "map";

    public List<CmsPublicHostMapTenantCache> Tenants { get; set; } = new();

    public List<CmsPublicHostTenantRecord> ToRecords() =>
        Tenants.Select(tenant => new CmsPublicHostTenantRecord
        {
            Id = tenant.Id,
            Label = tenant.Label,
            VerifiedHosts = tenant.VerifiedHosts ?? new List<string>()
        }).ToList();

    public static CmsPublicHostMapCacheItem From(IEnumerable<CmsPublicHostTenantRecord> records) =>
        new()
        {
            Tenants = records.Select(record => new CmsPublicHostMapTenantCache
            {
                Id = record.Id,
                Label = record.Label,
                VerifiedHosts = record.VerifiedHosts.ToList()
            }).ToList()
        };
}

public class CmsPublicHostMapTenantCache
{
    public Guid Id { get; set; }
    public string? Label { get; set; }
    public List<string> VerifiedHosts { get; set; } = new();
}
