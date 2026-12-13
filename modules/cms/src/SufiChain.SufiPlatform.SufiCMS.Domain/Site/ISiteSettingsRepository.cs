using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Site;

public interface ISiteSettingsRepository : IRepository<SiteSettings, Guid>
{
    /// <summary>Returns the settings of the current tenant (data filter applied), or null before seeding.</summary>
    Task<SiteSettings?> FindCurrentAsync(CancellationToken cancellationToken = default);
}
