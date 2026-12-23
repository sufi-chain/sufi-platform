using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

/// <summary>
/// Repository for inbox notification entities.
/// </summary>
public interface IInboxNotificationRepository : IRepository<InboxNotification, Guid>
{
    /// <summary>
    /// Gets a page of notifications for a user according to the given criteria.
    /// </summary>
    Task<List<InboxNotification>> GetPagedByUserAsync(
        InboxNotificationSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts notifications for a user according to the given criteria.
    /// </summary>
    Task<long> GetCountByUserAsync(
        InboxNotificationSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the number of unread notifications for a user.
    /// </summary>
    Task<long> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks all unread notifications of a user as read.
    /// </summary>
    Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes notifications older than the given date (retention cleanup).
    /// </summary>
    Task<int> DeleteOldAsync(
        DateTime olderThan,
        CancellationToken cancellationToken = default);
}
