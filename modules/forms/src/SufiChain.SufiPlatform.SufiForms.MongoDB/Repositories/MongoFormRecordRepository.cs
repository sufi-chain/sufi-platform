using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiForms.MongoDB;

public class MongoFormRecordRepository
    : MongoDbRepository<IFormsMongoDbContext, FormRecord, Guid>, IFormRecordRepository
{
    public MongoFormRecordRepository(IMongoDbContextProvider<IFormsMongoDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task<List<FormRecord>> GetListByFormKeyAsync(
        string formKey,
        int skipCount = 0,
        int maxResultCount = 50,
        string? sorting = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetQueryableAsync(cancellationToken)).Where(x => x.FormKey == formKey);

        query = sorting?.Contains("asc", StringComparison.OrdinalIgnoreCase) == true
            ? query.OrderBy(x => x.CreationTime)
            : query.OrderByDescending(x => x.CreationTime);

        return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(cancellationToken);
    }

    public virtual async Task<long> GetCountByFormKeyAsync(string formKey, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .LongCountAsync(x => x.FormKey == formKey, cancellationToken);
    }

    public virtual async Task<List<FormRecord>> GetByExternalReferenceAsync(
        string formKey,
        string externalReference,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.FormKey == formKey && x.ExternalReference == externalReference)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<List<FormRecord>> GetByWorkflowInstanceAsync(
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(cancellationToken))
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
    }
}
