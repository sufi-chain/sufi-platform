using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentVerificationLock : ITransientDependency
{
    public static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(50);

    private readonly IAbpDistributedLock _distributedLock;

    public PaymentVerificationLock(IAbpDistributedLock distributedLock)
    {
        _distributedLock = distributedLock;
    }

    public static string Name(Guid paymentId) => $"SufiFinance:Payments:Verify:{paymentId:N}";

    public virtual Task ExecuteAsync(
        Guid paymentId,
        Func<Task> verify,
        Func<Task> readCurrent,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            paymentId,
            async () =>
            {
                await verify();
                return true;
            },
            async () =>
            {
                await readCurrent();
                return true;
            },
            cancellationToken);
    }

    public virtual async Task<T> ExecuteAsync<T>(
        Guid paymentId,
        Func<Task<T>> verify,
        Func<Task<T>> readCurrent,
        CancellationToken cancellationToken = default)
    {
        await using var handle = await _distributedLock.TryAcquireAsync(
            Name(paymentId),
            WaitTimeout,
            cancellationToken);
        if (handle is null)
        {
            return await readCurrent();
        }

        try
        {
            return await verify();
        }
        catch (Exception exception) when (IsConcurrencyConflict(exception))
        {
            return await readCurrent();
        }
    }

    public static bool IsTerminal(PaymentStatus status)
    {
        return status is PaymentStatus.Completed
            or PaymentStatus.Failed
            or PaymentStatus.Expired
            or PaymentStatus.Refunded;
    }

    public static bool IsConcurrencyConflict(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is AbpDbConcurrencyException)
            {
                return true;
            }

            if (current.GetType().Name == "DbUpdateConcurrencyException")
            {
                return true;
            }
        }

        return false;
    }
}
