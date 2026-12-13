using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

public class EfCoreFormDefinitionRepository
    : EfCoreRepository<IFormsDbContext, FormDefinition, Guid>, IFormDefinitionRepository
{
    public EfCoreFormDefinitionRepository(IDbContextProvider<IFormsDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task<FormDefinition?> FindByKeyAsync(string key, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var query = includeDetails
            ? (await GetDbSetAsync()).Include(x => x.Fields)
            : (IQueryable<FormDefinition>)await GetDbSetAsync();

        return await query.FirstOrDefaultAsync(
            x => x.Key == key.Trim().ToLowerInvariant(),
            cancellationToken);
    }

    public virtual async Task<FormDefinition> GetByKeyAsync(string key, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var entity = await FindByKeyAsync(key, includeDetails, cancellationToken);
        if (entity == null)
        {
            throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(FormDefinition), key);
        }

        return entity;
    }

    public virtual async Task<List<FormDefinition>> GetListByStateAsync(FormPublishState state, bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var query = includeDetails
            ? (await GetDbSetAsync()).Include(x => x.Fields)
            : (IQueryable<FormDefinition>)await GetDbSetAsync();

        return await query.Where(x => x.PublishState == state).ToListAsync(cancellationToken);
    }

    public virtual async Task<List<FormDefinition>> GetPublishedAsync(bool includeDetails = false, CancellationToken cancellationToken = default)
    {
        var query = includeDetails
            ? (await GetDbSetAsync()).Include(x => x.Fields)
            : (IQueryable<FormDefinition>)await GetDbSetAsync();

        return await query
            .Where(x => x.PublishState == FormPublishState.Published && x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<bool> KeyExistsAsync(string key, Guid? ignoringId = null, CancellationToken cancellationToken = default)
    {
        var normalizedKey = key.Trim().ToLowerInvariant();
        var query = (await GetDbSetAsync()).Where(x => x.Key == normalizedKey);
        if (ignoringId.HasValue)
        {
            query = query.Where(x => x.Id != ignoringId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public virtual async Task<List<FormDefinition>> GetPagedListAsync(
        string? filter = null,
        FormPublishState? publishState = null,
        bool? isActive = null,
        int skipCount = 0,
        int maxResultCount = 50,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildFilterQueryAsync(filter, publishState, isActive, includeDetails);
        return await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<long> GetPagedCountAsync(
        string? filter = null,
        FormPublishState? publishState = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildFilterQueryAsync(filter, publishState, isActive, includeDetails: false);
        return await query.LongCountAsync(cancellationToken);
    }

    protected virtual async Task<IQueryable<FormDefinition>> BuildFilterQueryAsync(
        string? filter,
        FormPublishState? publishState,
        bool? isActive,
        bool includeDetails)
    {
        var query = includeDetails
            ? (await GetDbSetAsync()).Include(x => x.Fields)
            : (IQueryable<FormDefinition>)await GetDbSetAsync();

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var normalized = filter.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Name.ToLower().Contains(normalized) ||
                x.Key.ToLower().Contains(normalized) ||
                x.DisplayName.ToLower().Contains(normalized));
        }

        if (publishState.HasValue)
        {
            query = query.Where(x => x.PublishState == publishState.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        return query;
    }
}
