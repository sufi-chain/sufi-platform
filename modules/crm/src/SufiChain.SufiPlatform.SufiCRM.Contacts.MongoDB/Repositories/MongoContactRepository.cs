using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Repositories;

public class MongoContactRepository :
    MongoDbRepository<IContactsMongoDbContext, Contact, Guid>,
    IContactRepository
{
    protected IDataFilter<IMultiTenant> MultiTenantFilter { get; }

    public MongoContactRepository(
        IMongoDbContextProvider<IContactsMongoDbContext> dbContextProvider,
        IDataFilter<IMultiTenant> multiTenantFilter)
        : base(dbContextProvider)
    {
        MultiTenantFilter = multiTenantFilter;
    }

    public virtual async Task<Contact?> FindByInvitationTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        using (MultiTenantFilter.Disable())
        {
            var query = await GetQueryableAsync(cancellationToken);
            return await query.FirstOrDefaultAsync(x => x.InvitationToken == token, cancellationToken);
        }
    }

    public virtual async Task<Contact?> FindByUserIdentityIdAsync(Guid userIdentityId, CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync(cancellationToken);
        return await query.FirstOrDefaultAsync(x => x.UserIdentityId == userIdentityId, cancellationToken);
    }

    public virtual async Task<Contact?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalized = email.Trim().ToLowerInvariant();
        var query = await GetQueryableAsync(cancellationToken);
        return await query
            .Where(x => x.Email != null && x.Email.ToLower() == normalized)
            .OrderBy(x => x.CreationTime)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<Contact?> FindByTelegramUserIdAsync(string telegramUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(telegramUserId))
        {
            return null;
        }

        var id = telegramUserId.Trim();
        var query = await GetQueryableAsync(cancellationToken);
        return await query.FirstOrDefaultAsync(x => x.TelegramUserId == id, cancellationToken);
    }

    public virtual async Task<List<Contact>> FindNearestAsync(
        double latitude,
        double longitude,
        double radiusKm,
        int maxResults,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync(cancellationToken);
        var contacts = await query
            .Where(x => x.Latitude != null && x.Longitude != null)
            .ToListAsync(cancellationToken);

        return contacts
            .Select(x => new
            {
                Contact = x,
                Distance = HaversineKm(latitude, longitude, x.Latitude!.Value, x.Longitude!.Value)
            })
            .Where(x => x.Distance <= radiusKm)
            .OrderBy(x => x.Distance)
            .Take(maxResults)
            .Select(x => x.Contact)
            .ToList();
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2))
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
