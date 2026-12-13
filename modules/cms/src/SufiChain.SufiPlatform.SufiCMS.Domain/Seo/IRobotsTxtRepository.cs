using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

public interface IRobotsTxtRepository : IRepository<RobotsTxt, Guid>
{
    Task<RobotsTxt?> GetAsync(Guid? tenantId = null, CancellationToken cancellationToken = default);
}
