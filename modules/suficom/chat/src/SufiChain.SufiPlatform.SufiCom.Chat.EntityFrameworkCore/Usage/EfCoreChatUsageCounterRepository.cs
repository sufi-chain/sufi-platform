using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public class EfCoreChatUsageCounterRepository : EfCoreRepository<ISufiComChatDbContext, ChatUsageCounter, Guid>, IChatUsageCounterRepository
{
    protected new IGuidGenerator GuidGenerator { get; }

    public EfCoreChatUsageCounterRepository(
        IDbContextProvider<ISufiComChatDbContext> dbContextProvider,
        IGuidGenerator guidGenerator)
        : base(dbContextProvider)
    {
        GuidGenerator = guidGenerator;
    }

    public virtual async Task<long> GetCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId && x.CounterKey == counterKey && x.Period == period && x.PeriodStart == periodStart)
            .Select(x => x.Count)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetTokenCountAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .Where(x => x.TenantId == tenantId && x.CounterKey == counterKey && x.Period == period && x.PeriodStart == periodStart)
            .Select(x => x.TokenCount)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task IncrementAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        DateTime periodEnd,
        long count = 1,
        long tokenCount = 0,
        CancellationToken cancellationToken = default,
        bool joinAmbientUnitOfWork = false)
    {
        // The daily tenant row is shared by every message. Commit it here so a caller that
        // continues into a model call cannot keep this row locked until that call returns.
        // An assistant charge passes joinAmbientUnitOfWork so the quota and its charge row commit together.
        if (!joinAmbientUnitOfWork)
        {
            using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await IncrementCoreAsync(tenantId, counterKey, period, periodStart, periodEnd, count, tokenCount, cancellationToken);
            await uow.CompleteAsync(GetCancellationToken(cancellationToken));
            return;
        }

        await IncrementCoreAsync(tenantId, counterKey, period, periodStart, periodEnd, count, tokenCount, cancellationToken);
    }

    public virtual async Task<bool> InsertChargeAsync(
        Guid? tenantId,
        string chargeKey,
        CancellationToken cancellationToken = default)
    {
        var db = (DbContext)await GetDbContextAsync();
        return await ChatUsageCounterStore.InsertChargeAsync(
            db,
            tenantId,
            chargeKey,
            GuidGenerator.Create(),
            beforeInsert: null,
            GetCancellationToken(cancellationToken));
    }

    private async Task IncrementCoreAsync(
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        DateTime periodEnd,
        long count,
        long tokenCount,
        CancellationToken cancellationToken)
    {
        var db = (DbContext)await GetDbContextAsync();
        await ChatUsageCounterStore.IncrementAsync(
            db,
            tenantId,
            counterKey,
            period,
            periodStart,
            periodEnd,
            count,
            tokenCount,
            GuidGenerator.Create(),
            beforeMutation: null,
            GetCancellationToken(cancellationToken));
    }
}
