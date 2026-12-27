using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// Runs LiveChat AI turns outside the distributed-event inbox (sufi-chain#386).
/// </summary>
public interface ILiveChatAiTurnQueue
{
    /// <summary>
    /// Queues one AI turn on the session's lane and returns at once.
    /// Turns for one session run in order; different sessions run in parallel.
    /// </summary>
    void Enqueue<TEto>(
        Guid chatSessionId,
        Guid? tenantId,
        TEto eventData,
        Func<LiveChatAiReplyHandler, TEto, Task> work)
        where TEto : class;
}

/// <summary>
/// The AI call takes seconds. Running it inside the inbox handler kept the inbox transaction
/// open for the whole model round trip, so later events and other requests that touch the same
/// rows waited behind it. Each turn here gets a fresh DI scope, the event's tenant and its own
/// non-transactional unit of work, the same shape <c>ChatAssistantTurnQueue</c> uses.
/// </summary>
public class LiveChatAiTurnQueue : ILiveChatAiTurnQueue, ISingletonDependency
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LiveChatAiTurnQueue> _logger;
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Queue<Func<Task>>> _lanes = new();

    public LiveChatAiTurnQueue(IServiceScopeFactory scopeFactory, ILogger<LiveChatAiTurnQueue> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Sessions that have queued or running turns.</summary>
    public int ActiveLaneCount
    {
        get
        {
            lock (_gate)
            {
                return _lanes.Count;
            }
        }
    }

    /// <summary>
    /// Copies an event before it leaves the handler. The bus may reuse the instance, and a shared
    /// reference would make a later turn look like a duplicate of the first.
    /// </summary>
    public static TEto Copy<TEto>(TEto eventData)
        where TEto : class
    {
        ArgumentNullException.ThrowIfNull(eventData);
        return JsonSerializer.Deserialize<TEto>(JsonSerializer.Serialize(eventData))!;
    }

    public virtual void Enqueue<TEto>(
        Guid chatSessionId,
        Guid? tenantId,
        TEto eventData,
        Func<LiveChatAiReplyHandler, TEto, Task> work)
        where TEto : class
    {
        ArgumentNullException.ThrowIfNull(eventData);
        ArgumentNullException.ThrowIfNull(work);

        Func<Task> turn = () => RunTurnAsync(chatSessionId, tenantId, eventData, work);
        bool startDrainer;
        lock (_gate)
        {
            if (_lanes.TryGetValue(chatSessionId, out var pending))
            {
                pending.Enqueue(turn);
                startDrainer = false;
            }
            else
            {
                var lane = new Queue<Func<Task>>();
                lane.Enqueue(turn);
                _lanes[chatSessionId] = lane;
                startDrainer = true;
            }
        }

        if (startDrainer)
        {
            // The caller runs inside the inbox with an ambient tenant, principal and unit of work.
            // Do not let those AsyncLocal values flow into the background lane.
            using var flowSuppression = ExecutionContext.SuppressFlow();
            _ = Task.Run(() => DrainAsync(chatSessionId));
        }
    }

    protected virtual async Task RunTurnAsync<TEto>(
        Guid chatSessionId,
        Guid? tenantId,
        TEto eventData,
        Func<LiveChatAiReplyHandler, TEto, Task> work)
        where TEto : class
    {
        using var scope = _scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var currentTenant = services.GetRequiredService<ICurrentTenant>();
        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();

        using (currentTenant.Change(tenantId))
        {
            using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            var handler = services.GetRequiredService<LiveChatAiReplyHandler>();
            await work(handler, eventData);
            await uow.CompleteAsync();
        }
    }

    private async Task DrainAsync(Guid chatSessionId)
    {
        while (true)
        {
            Func<Task> turn;
            lock (_gate)
            {
                if (!_lanes.TryGetValue(chatSessionId, out var pending) || pending.Count == 0)
                {
                    _lanes.Remove(chatSessionId);
                    return;
                }

                turn = pending.Dequeue();
            }

            try
            {
                await turn();
            }
            catch (Exception ex)
            {
                // Keep later turns for this session moving.
                _logger.LogError(
                    ex,
                    "LiveChat AI turn failed on the session lane. ChatSessionId={ChatSessionId}",
                    chatSessionId);
            }
        }
    }
}
