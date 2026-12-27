using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.Guids;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoTicketNumberSequenceRepository :
    MongoDbRepository<ITicketingMongoDbContext, TicketNumberSequence, Guid>,
    ITicketNumberSequenceRepository
{
    private const int MaxRetries = 10;

    private readonly IGuidGenerator _guidGenerator;

    public MongoTicketNumberSequenceRepository(
        IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
        : base(dbContextProvider)
    {
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<long> GetNextNumberAsync(
        Guid? tenantId,
        long startValue,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < MaxRetries; attempt++)
        {
            var sequence = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
                .FirstOrDefaultAsync(x => x.TenantId == tenantId, GetCancellationToken(cancellationToken));

            if (sequence == null)
            {
                try
                {
                    sequence = new TicketNumberSequence(
                        _guidGenerator.Create(),
                        tenantId,
                        startValue > 0 ? startValue - 1 : 0);

                    await InsertAsync(sequence, autoSave: true, cancellationToken: cancellationToken);
                }
                catch (MongoWriteException)
                {
                    continue;
                }
            }

            var nextNumber = sequence.GetNextNumber();

            try
            {
                await UpdateAsync(sequence, autoSave: true, cancellationToken: cancellationToken);
                return nextNumber;
            }
            catch (AbpDbConcurrencyException)
            {
            }
        }

        throw new BusinessException(TicketingErrorCodes.TicketNumberSequenceConflict);
    }
}
