using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;

/// <summary>
/// Append-only handoff audit store. Reads only — never mutate audit rows.
/// </summary>
public interface ILiveChatHandoffAuditRepository : IRepository<LiveChatHandoffAudit, Guid>
{
    /// <summary>Timeline for a session, oldest first.</summary>
    Task<List<LiveChatHandoffAudit>> GetBySessionAsync(Guid sessionProfileId, CancellationToken cancellationToken = default);
}
