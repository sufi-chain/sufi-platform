using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;

/// <summary>
/// Durable Finance consumer receipt store.
/// </summary>
public sealed class EfCoreEventInboxStore :
    IEventInboxStore,
    ITransientDependency
{
    private static readonly TimeSpan ProcessingLease = TimeSpan.FromMinutes(10);

    private readonly IDbContextProvider<ISufiFinanceDbContext> _dbContextProvider;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public EfCoreEventInboxStore(
        IDbContextProvider<ISufiFinanceDbContext> dbContextProvider,
        IGuidGenerator guidGenerator,
        IClock clock)
    {
        _dbContextProvider = dbContextProvider;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public async Task<bool> TryBeginAsync(
        Guid eventId,
        Guid? tenantId,
        string consumer,
        string? correlationId = null,
        string? causationId = null,
        CancellationToken cancellationToken = default)
    {
        if (eventId == Guid.Empty)
            return true;

        var normalizedConsumer = NormalizeConsumer(consumer);
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var now = _clock.Now;
        var record = await FindRecordAsync(
            dbContext,
            eventId,
            tenantId,
            normalizedConsumer,
            cancellationToken);

        if (record is null)
        {
            record = new EventInboxReceiptRecord(
                _guidGenerator.Create(),
                eventId,
                tenantId,
                normalizedConsumer,
                correlationId,
                causationId);
            record.BeginProcessing(now);
            dbContext.EventInboxReceipts.Add(record);

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                // Another delivery won the unique (tenant, consumer, event) claim.
                dbContext.Entry(record).State = EntityState.Detached;
                record = await FindRecordAsync(
                    dbContext,
                    eventId,
                    tenantId,
                    normalizedConsumer,
                    cancellationToken);
                if (record is null)
                    throw;
            }
        }

        if (record.Status is EventProcessingStatus.Processed or EventProcessingStatus.DeadLettered)
            return false;

        if (record.Status == EventProcessingStatus.RetryScheduled &&
            record.NextAttemptAt.HasValue &&
            record.NextAttemptAt.Value > now)
        {
            return false;
        }

        if (record.Status == EventProcessingStatus.Processing &&
            record.ProcessingStartedAt.HasValue &&
            record.ProcessingStartedAt.Value > now.Subtract(ProcessingLease))
        {
            return false;
        }

        record.BeginProcessing(now);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task MarkProcessedAsync(
        Guid eventId,
        Guid? tenantId,
        string consumer,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var record = await FindRecordAsync(
            dbContext,
            eventId,
            tenantId,
            NormalizeConsumer(consumer),
            cancellationToken);
        if (record is null)
            return;

        record.Status = EventProcessingStatus.Processed;
        record.ProcessedAt = _clock.Now;
        record.ProcessingStartedAt = null;
        record.NextAttemptAt = null;
        record.LastError = null;
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkRetryAsync(
        Guid eventId,
        Guid? tenantId,
        string consumer,
        DateTime nextAttemptAt,
        string error,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var record = await FindRecordAsync(
            dbContext,
            eventId,
            tenantId,
            NormalizeConsumer(consumer),
            cancellationToken);
        if (record is null)
            return;

        record.Status = EventProcessingStatus.RetryScheduled;
        record.NextAttemptAt = nextAttemptAt;
        record.ProcessingStartedAt = null;
        record.LastFailedAt = _clock.Now;
        record.LastError = TruncateError(error);
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkDeadLetteredAsync(
        Guid eventId,
        Guid? tenantId,
        string consumer,
        string error,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var record = await FindRecordAsync(
            dbContext,
            eventId,
            tenantId,
            NormalizeConsumer(consumer),
            cancellationToken);
        if (record is null)
            return;

        record.Status = EventProcessingStatus.DeadLettered;
        record.ProcessingStartedAt = null;
        record.NextAttemptAt = null;
        record.LastFailedAt = _clock.Now;
        record.LastError = TruncateError(error);
        record.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<EventInboxReceipt?> FindAsync(
        Guid eventId,
        Guid? tenantId,
        string consumer,
        CancellationToken cancellationToken = default)
    {
        var record = await FindRecordAsync(
            await _dbContextProvider.GetDbContextAsync(),
            eventId,
            tenantId,
            consumer,
            cancellationToken);
        return record?.ToReceipt();
    }

    private static async Task<EventInboxReceiptRecord?> FindRecordAsync(
        ISufiFinanceDbContext dbContext,
        Guid eventId,
        Guid? tenantId,
        string consumer,
        CancellationToken cancellationToken) =>
        await dbContext.EventInboxReceipts.SingleOrDefaultAsync(
            item => item.EventId == eventId &&
                    item.TenantId == tenantId &&
                    item.Consumer == NormalizeConsumer(consumer),
            cancellationToken);

    private static string NormalizeConsumer(string consumer) =>
        string.IsNullOrWhiteSpace(consumer)
            ? throw new ArgumentException("Consumer is required.", nameof(consumer))
            : consumer.Trim();

    private static string TruncateError(string error) =>
        string.IsNullOrWhiteSpace(error)
            ? "Unknown event-processing failure."
            : error.Length <= 4000 ? error : error[..4000];
}
