using SufiChain.SufiPlatform.SufiCMS.Delivery;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Data;

/// <summary>
/// Copies verified CMS custom domains onto the host tenant index.
/// Runs on the host seed only. A tenant seed would read through the tenant connection.
/// </summary>
public class CmsCustomDomainHostIndexSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly CmsCustomDomainHostIndex _index;

    public CmsCustomDomainHostIndexSeedContributor(CmsCustomDomainHostIndex index)
    {
        _index = index;
    }

    public virtual Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId != null)
        {
            return Task.CompletedTask;
        }

        return _index.BackfillAsync();
    }
}
