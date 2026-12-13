using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public interface IRedirectRuleRepository : IRepository<RedirectRule, Guid>
{
    Task<RedirectRule?> FindByFromPathAsync(string fromPath, Guid? tenantId = null, CancellationToken cancellationToken = default);
    Task<List<RedirectRule>> GetActiveListAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
}
