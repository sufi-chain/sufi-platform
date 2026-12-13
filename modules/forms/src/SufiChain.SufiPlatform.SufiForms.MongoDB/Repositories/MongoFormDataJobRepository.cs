using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

public class MongoFormDataJobRepository
    : MongoDbRepository<IFormsMongoDbContext, FormDataJob, Guid>, IFormDataJobRepository
{
    public MongoFormDataJobRepository(IMongoDbContextProvider<IFormsMongoDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task<List<FormDataJob>> GetListByFormKeyAsync(
        string formKey,
        FormDataJobStatus? status = null,
        int skipCount = 0,
        int maxResultCount = 20,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.FormKey == formKey);
        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        return await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<List<FormDataJob>> GetListByRequesterAsync(
        Guid requestedByUserId,
        int skipCount = 0,
        int maxResultCount = 20,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.RequestedByUserId == requestedByUserId)
            .OrderByDescending(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<bool> HasRunningJobAsync(
        Guid formDefinitionId,
        FormDataJobType jobType,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .AnyAsync(
                x => x.FormDefinitionId == formDefinitionId &&
                     x.JobType == jobType &&
                     (x.Status == FormDataJobStatus.Pending || x.Status == FormDataJobStatus.Running),
                cancellationToken);
    }
}
