using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

public static class ChatUsageCounterStore
{
    public static async Task IncrementAsync(
        DbContext db,
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart,
        DateTime periodEnd,
        long count,
        long tokenCount,
        Guid newId,
        Func<Task>? beforeMutation,
        CancellationToken cancellationToken)
    {
        if (beforeMutation != null)
        {
            await beforeMutation();
        }

        var updated = await Matching(db, tenantId, counterKey, period, periodStart)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Count, x => x.Count + count)
                    .SetProperty(x => x.TokenCount, x => x.TokenCount + tokenCount),
                cancellationToken);
        if (updated > 0)
        {
            return;
        }

        var counter = new ChatUsageCounter(newId, tenantId, counterKey, period, periodStart, periodEnd);
        counter.Increment(count, tokenCount);
        db.Set<ChatUsageCounter>().Add(counter);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.Entry(counter).State = EntityState.Detached;
            await Matching(db, tenantId, counterKey, period, periodStart)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Count, x => x.Count + count)
                        .SetProperty(x => x.TokenCount, x => x.TokenCount + tokenCount),
                    cancellationToken);
        }
    }

    public static async Task<bool> InsertChargeAsync(
        DbContext db,
        Guid? tenantId,
        string chargeKey,
        Guid newId,
        Func<Task>? beforeInsert,
        CancellationToken cancellationToken)
    {
        var exists = await db.Set<ChatUsageCounter>().AnyAsync(
            x => x.TenantId == tenantId &&
                 x.CounterKey == chargeKey &&
                 x.Period == ChatUsageCounterPeriod.Session &&
                 x.PeriodStart == DateTime.MinValue,
            cancellationToken);
        if (exists)
        {
            return false;
        }

        if (beforeInsert != null)
        {
            await beforeInsert();
        }

        var counter = new ChatUsageCounter(
            newId,
            tenantId,
            chargeKey,
            ChatUsageCounterPeriod.Session,
            DateTime.MinValue,
            DateTime.MaxValue);
        counter.Increment(1, 0);
        db.Set<ChatUsageCounter>().Add(counter);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.Entry(counter).State = EntityState.Detached;
            return false;
        }
    }

    public static string SqlServerHostFilter =>
        ChatDbContextModelCreatingExtensions.HostUsageCounterFilter("Microsoft.EntityFrameworkCore.SqlServer");

    private static IQueryable<ChatUsageCounter> Matching(
        DbContext db,
        Guid? tenantId,
        string counterKey,
        ChatUsageCounterPeriod period,
        DateTime periodStart)
    {
        return db.Set<ChatUsageCounter>().Where(x =>
            x.TenantId == tenantId &&
            x.CounterKey == counterKey &&
            x.Period == period &&
            x.PeriodStart == periodStart);
    }

    private static bool IsUniqueViolation(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
