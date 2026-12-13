using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Application service for the current user's in-app notification inbox.
/// </summary>
public interface IInboxNotificationAppService : IApplicationService
{
    /// <summary>
    /// Gets a paged list of the current user's notifications.
    /// </summary>
    Task<PagedResultDto<InboxNotificationDto>> GetListAsync(GetInboxInput input);

    /// <summary>
    /// Gets the current user's unread notification count.
    /// </summary>
    Task<InboxUnreadCountDto> GetUnreadCountAsync();

    /// <summary>
    /// Marks a notification as read.
    /// </summary>
    Task MarkAsReadAsync(Guid id);

    /// <summary>
    /// Marks all of the current user's notifications as read.
    /// </summary>
    Task MarkAllAsReadAsync();

    /// <summary>
    /// Deletes a notification from the current user's inbox.
    /// </summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Gets the available notification categories (tags in the inbox tag scope).
    /// </summary>
    Task<List<InboxCategoryDto>> GetCategoriesAsync();
}
