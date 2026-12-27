using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;

public interface ILiveChatInboxConfigRepository : IRepository<LiveChatInboxConfig, Guid>
{
    /// <summary>Lookup by the opaque embed token (unique per tenant).</summary>
    Task<LiveChatInboxConfig?> FindByEmbedTokenAsync(string embedToken, bool includeDetails = false, CancellationToken cancellationToken = default);

    /// <summary>Lookup by slug within a project.</summary>
    Task<LiveChatInboxConfig?> FindBySlugAsync(Guid projectId, string slug, CancellationToken cancellationToken = default);

    /// <summary>All inboxes owned by a project (Project Settings tab source).</summary>
    Task<List<LiveChatInboxConfig>> GetListByProjectAsync(Guid projectId, bool includeInactive = false, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(Guid projectId, string slug, Guid? excludingId = null, CancellationToken cancellationToken = default);
}
