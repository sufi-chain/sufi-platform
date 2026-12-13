using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public interface IContactRepository : IRepository<Contact, Guid>
{
    Task<Contact?> FindByInvitationTokenAsync(string token, CancellationToken cancellationToken = default);

    Task<Contact?> FindByUserIdentityIdAsync(Guid userIdentityId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Oldest contact whose email matches <paramref name="email"/>, ignoring case.
    /// </summary>
    Task<Contact?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Contact stored with this exact Telegram user id, after trim.</summary>
    Task<Contact?> FindByTelegramUserIdAsync(string telegramUserId, CancellationToken cancellationToken = default);

    Task<List<Contact>> FindNearestAsync(
        double latitude,
        double longitude,
        double radiusKm,
        int maxResults,
        CancellationToken cancellationToken = default);
}
