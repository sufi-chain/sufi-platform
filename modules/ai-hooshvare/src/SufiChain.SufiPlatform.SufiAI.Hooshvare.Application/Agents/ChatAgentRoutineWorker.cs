using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Claims due clock and interval routines once a minute.
/// Event routines stay waiting until <see cref="RunMatchingEventsAsync"/>.
/// </summary>
public class ChatAgentRoutineWorker : AsyncPeriodicBackgroundWorkerBase
{
    public const string LockName = "SufiAI:Hooshvare:ChatAgentRoutines";

    public ChatAgentRoutineWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60_000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ChatAgentRoutineWorker>>();
        try
        {
            var distributedLock = services.GetRequiredService<IAbpDistributedLock>();
            await using var handle = await distributedLock.TryAcquireAsync(
                LockName,
                cancellationToken: workerContext.CancellationToken);
            if (handle is null)
            {
                return;
            }

            await RunDueAsync(services, workerContext.CancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Chat Agent routines could not be claimed.");
        }
    }

    public static async Task RunDueAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var clock = services.GetRequiredService<IClock>();
        var now = clock.Now;
        var dueIds = await ListDueIdsAsync(services, now, cancellationToken);
        var scopes = services.GetRequiredService<IServiceScopeFactory>();
        foreach (var id in dueIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var scope = scopes.CreateScope();
            await RunOneAsync(scope.ServiceProvider, id, now, cancellationToken);
        }
    }

    private static async Task<List<Guid>> ListDueIdsAsync(
        IServiceProvider services,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>();
        var dataFilter = services.GetRequiredService<IDataFilter>();
        using var uow = unitOfWork.Begin(requiresNew: true);
        using (dataFilter.Disable<IMultiTenant>())
        {
            var routines = services.GetRequiredService<IRepository<ChatAgentRoutine, Guid>>();
            var due = await routines.GetListAsync(
                routine => !routine.IsPaused && routine.NextRunAt != null && routine.NextRunAt <= now,
                cancellationToken: cancellationToken);
            await uow.CompleteAsync(cancellationToken);
            return due.Select(routine => routine.Id).ToList();
        }
    }

    private static async Task RunOneAsync(
        IServiceProvider services,
        Guid id,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var logger = services.GetRequiredService<ILogger<ChatAgentRoutineWorker>>();
        var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>();
        var dataFilter = services.GetRequiredService<IDataFilter>();
        using var uow = unitOfWork.Begin(requiresNew: true);
        using (dataFilter.Disable<IMultiTenant>())
        {
            var routines = services.GetRequiredService<IRepository<ChatAgentRoutine, Guid>>();
            var routine = await routines.FindAsync(id, cancellationToken: cancellationToken);
            if (routine == null || routine.IsPaused || routine.NextRunAt == null || routine.NextRunAt > now)
            {
                return;
            }

            var tenants = services.GetRequiredService<ICurrentTenant>();
            var principals = services.GetRequiredService<ICurrentPrincipalAccessor>();
            var orchestrator = services.GetRequiredService<IChatAgentOrchestratorAppService>();
            var guids = services.GetRequiredService<IGuidGenerator>();
            using (tenants.Change(routine.TenantId))
            using (principals.Change(PrincipalFor(routine.OwnerUserId)))
            {
                try
                {
                    await orchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput
                    {
                        SessionId = routine.SessionId,
                        UserMessageId = guids.Create(),
                        Text = routine.Instruction,
                        AgentProfileId = routine.AgentProfileId
                    }, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Chat Agent routine {RoutineId} was not completed.", routine.Id);
                    return;
                }
            }

            routine.MarkRan(now);
            await routines.UpdateAsync(routine, autoSave: true, cancellationToken: cancellationToken);
        }

        await uow.CompleteAsync(cancellationToken);
    }

    private static ClaimsPrincipal PrincipalFor(Guid userId)
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim(AbpClaimTypes.UserId, userId.ToString()) },
            authenticationType: "ChatAgentRoutine");
        return new ClaimsPrincipal(identity);
    }

    public static async Task RunMatchingEventsAsync(IServiceProvider services, string eventName, string? subjectRef)
    {
        var routines = services.GetRequiredService<IRepository<ChatAgentRoutine, Guid>>();
        var orchestrator = services.GetRequiredService<IChatAgentOrchestratorAppService>();
        var guids = services.GetRequiredService<IGuidGenerator>();
        var matches = await routines.GetListAsync(routine =>
            !routine.IsPaused && routine.EventName == eventName);
        foreach (var routine in matches.Where(routine =>
                     string.IsNullOrWhiteSpace(routine.SubjectRef) ||
                     string.Equals(routine.SubjectRef, subjectRef, StringComparison.OrdinalIgnoreCase)))
        {
            await orchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput
            {
                SessionId = routine.SessionId,
                UserMessageId = guids.Create(),
                Text = routine.Instruction,
                AgentProfileId = routine.AgentProfileId
            });
            routine.Pause();
            await routines.UpdateAsync(routine, autoSave: true);
        }
    }
}
