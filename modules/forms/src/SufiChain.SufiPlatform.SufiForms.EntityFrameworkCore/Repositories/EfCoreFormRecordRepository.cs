using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore;

public class EfCoreFormRecordRepository
    : EfCoreRepository<IFormsDbContext, FormRecord, Guid>, IFormRecordRepository
{
    public EfCoreFormRecordRepository(IDbContextProvider<IFormsDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task<List<FormRecord>> GetListByFormKeyAsync(
        string formKey,
        int skipCount = 0,
        int maxResultCount = 50,
        string? sorting = null,
        CancellationToken cancellationToken = default)
    {
        var query = (await GetDbSetAsync()).Where(x => x.FormKey == formKey);

        if (!string.IsNullOrWhiteSpace(sorting))
        {
            // Simplified sorting; EF dynamic ordering should be wired via a library or switch
            query = sorting.Contains("desc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderByDescending(x => x.CreationTime)
                : query.OrderBy(x => x.CreationTime);
        }
        else
        {
            query = query.OrderByDescending(x => x.CreationTime);
        }

        return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(cancellationToken);
    }

    public virtual async Task<long> GetCountByFormKeyAsync(string formKey, CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync()).LongCountAsync(x => x.FormKey == formKey, cancellationToken);
    }

    public virtual async Task<List<FormRecord>> GetByExternalReferenceAsync(
        string formKey,
        string externalReference,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.FormKey == formKey && x.ExternalReference == externalReference)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<List<FormRecord>> GetByWorkflowInstanceAsync(
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.WorkflowInstanceId == workflowInstanceId)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync(cancellationToken);
    }
}
