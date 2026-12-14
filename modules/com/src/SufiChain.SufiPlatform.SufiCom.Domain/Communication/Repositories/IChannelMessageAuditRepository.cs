using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Communication.Repositories;

/// <summary>
/// Repository for unified channel message audit rows.
/// </summary>
public interface IChannelMessageAuditRepository : IRepository<Entities.ChannelMessageAudit, Guid>
{
    /// <summary>
    /// Deletes audit rows older than the cutoff in batches.
    /// </summary>
    Task<int> DeleteOlderThanAsync(
        DateTime olderThan,
        int batchSize = ChannelMessageAuditConsts.DefaultCleanupBatchSize,
        CancellationToken cancellationToken = default);
}
