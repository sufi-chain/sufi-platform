using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>
/// Inbox CRUD + embed-token rotation. Inboxes are project-scoped — every read/write is
/// bounded by <c>ProjectId</c>. <c>GetListByProjectAsync</c> backs the unified Project
/// Settings · LiveChat tab. Create/update stamp <c>ProjectId</c> from caller context.
/// </summary>
public interface ILiveChatInboxAppService : IApplicationService
{
    Task<LiveChatInboxConfigDto> GetAsync(Guid id);
    Task<PagedResultDto<LiveChatInboxConfigDto>> GetListAsync(GetLiveChatInboxesInput input);

    /// <summary>All inboxes owned by a project (Project Settings tab source).</summary>
    Task<ListResultDto<LiveChatInboxConfigDto>> GetListByProjectAsync(Guid projectId, bool includeInactive = false);

    Task<LiveChatInboxConfigDto> CreateAsync(CreateLiveChatInboxInput input);
    Task<LiveChatInboxConfigDto> UpdateAsync(Guid id, UpdateLiveChatInboxInput input);
    Task DeleteAsync(Guid id);

    /// <summary>Rotate the opaque widget embed token.</summary>
    Task<LiveChatInboxConfigDto> RotateEmbedTokenAsync(Guid id);

    /// <summary>Published forms in this tenant that an inbox may use as its intake form.</summary>
    Task<ListResultDto<LiveChatPublishedIntakeFormDto>> GetPublishedIntakeFormsAsync();

    /// <summary>Active anonymous inboxes in the current tenant that may be the tokenless /support/chat inbox.</summary>
    Task<ListResultDto<LiveChatDefaultInboxChoiceDto>> GetDefaultInboxChoicesAsync();
}
