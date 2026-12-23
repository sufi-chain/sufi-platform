using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>
/// Copies a tenant's verified CMS custom domains onto the host tenant aggregate.
/// The write runs with the host tenant current, so a tenant default connection
/// cannot store the index in the tenant database.
/// </summary>
public class CmsCustomDomainHostIndex : ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantRepository _tenants;
    private readonly ICmsCustomDomainRepository _domains;
    private readonly IGuidGenerator _guidGenerator;

    public CmsCustomDomainHostIndex(
        ICurrentTenant currentTenant,
        ITenantRepository tenants,
        ICmsCustomDomainRepository domains,
        IGuidGenerator guidGenerator)
    {
        _currentTenant = currentTenant;
        _tenants = tenants;
        _domains = domains;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task ApplyAsync(CmsCustomDomain domain, bool removed, CancellationToken cancellationToken = default)
    {
        if (domain.TenantId == null)
        {
            return;
        }

        var normalized = Normalize(domain.Host);
        if (normalized == null)
        {
            return;
        }

        using (_currentTenant.Change(null))
        {
            var tenant = await _tenants.FindAsync(domain.TenantId.Value, includeDetails: true, cancellationToken: cancellationToken);
            if (tenant == null)
            {
                return;
            }

            if (await OwnedBySomeoneElseAsync(tenant.Id, normalized, cancellationToken))
            {
                return;
            }

            var changed = removed || domain.Status != CmsCustomDomainStatus.Verified
                ? tenant.RemoveCustomDomain(normalized)
                : tenant.UpsertVerifiedCustomDomain(_guidGenerator.Create(), normalized);
            if (changed)
            {
                await _tenants.UpdateAsync(tenant, autoSave: true, cancellationToken: cancellationToken);
            }
        }
    }

    public virtual async Task BackfillAsync(CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(null))
        {
            var tenants = await _tenants.GetListAsync(
                sorting: string.Empty,
                maxResultCount: int.MaxValue,
                skipCount: 0,
                filter: string.Empty,
                includeDetails: true,
                cancellationToken: cancellationToken);
            foreach (var tenant in tenants)
            {
                List<CmsCustomDomain> verified;
                using (_currentTenant.Change(tenant.Id))
                {
                    verified = await _domains.GetVerifiedListAsync(cancellationToken);
                }

                var changed = false;
                foreach (var domain in verified)
                {
                    if (domain.TenantId != tenant.Id || domain.Status != CmsCustomDomainStatus.Verified)
                    {
                        continue;
                    }

                    var normalized = Normalize(domain.Host);
                    if (normalized == null || await OwnedBySomeoneElseAsync(tenant.Id, normalized, cancellationToken))
                    {
                        continue;
                    }

                    changed |= tenant.UpsertVerifiedCustomDomain(_guidGenerator.Create(), normalized);
                }

                if (changed)
                {
                    await _tenants.UpdateAsync(tenant, autoSave: true, cancellationToken: cancellationToken);
                }
            }
        }
    }

    private async Task<bool> OwnedBySomeoneElseAsync(Guid tenantId, string host, CancellationToken cancellationToken)
    {
        var owner = await _tenants.FindByDomainHostAsync(host, includeDetails: false, cancellationToken: cancellationToken);
        return owner != null && owner.Id != tenantId;
    }

    private static string? Normalize(string? host)
    {
        var relaxed = CmsPublicHosts.Normalize(host);
        if (string.IsNullOrEmpty(relaxed))
        {
            return null;
        }

        try
        {
            return TenantDomainName.NormalizeHost(relaxed);
        }
        catch (Volo.Abp.BusinessException exception) when (exception.Code == TenantsErrorCodes.InvalidDomainHost)
        {
            return null;
        }
    }
}
