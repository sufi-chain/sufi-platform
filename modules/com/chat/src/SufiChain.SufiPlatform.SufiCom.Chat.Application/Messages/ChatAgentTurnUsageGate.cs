using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using DependencyAttribute = Volo.Abp.DependencyInjection.DependencyAttribute;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

/// <summary>
/// Inbox Home Agent turns go through <see cref="IChatAgentOrchestratorAppService"/>.
/// This gate asks <see cref="IChatAgentTurnEntitlement"/> before the inner call and records
/// the completed model turn once. The same entitlement gates the other agent entry points.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IChatAgentOrchestratorAppService))]
public class ChatAgentTurnUsageGate : IChatAgentOrchestratorAppService, ITransientDependency
{
    private readonly ChatAgentOrchestratorAppService? _inner;
    private readonly IChatAgentTurnEntitlement? _entitlement;
    private readonly IRepository<AgentRun, Guid>? _runs;

    public ChatAgentTurnUsageGate(
        ChatAgentOrchestratorAppService inner,
        IChatAgentTurnEntitlement entitlement,
        IRepository<AgentRun, Guid> runs)
    {
        _inner = inner;
        _entitlement = entitlement;
        _runs = runs;
    }

    public ChatAgentTurnUsageGate(IServiceProvider serviceProvider)
    {
        _inner = serviceProvider.GetService<ChatAgentOrchestratorAppService>();
        _entitlement = serviceProvider.GetService<IChatAgentTurnEntitlement>();
        _runs = serviceProvider.GetService<IRepository<AgentRun, Guid>>();
    }

    public virtual async Task<ChatAgentTurnResultDto> HandleUserMessageAsync(
        ChatAgentUserTurnInput input,
        CancellationToken cancellationToken = default)
    {
        if (_inner == null || _entitlement == null)
        {
            return Unavailable();
        }

        await _entitlement.EnsureAgentInPlanAsync(cancellationToken);
        await _entitlement.EnsureQuotaAsync(input.SessionId, cancellationToken);
        ChatAgentTurnResultDto result;
        using (ChatAgentTurnRecording.SuppressInner())
        {
            result = await _inner.HandleUserMessageAsync(input, cancellationToken);
        }

        await RecordAsync(input.SessionId, result);
        return result;
    }

    public virtual async Task<ChatAgentTurnResultDto> ContinueAsync(ChatAgentContinueInput input)
    {
        if (_inner == null || _entitlement == null)
        {
            return Unavailable();
        }

        await _entitlement.EnsureAgentInPlanAsync();
        var sessionId = await TryReadSessionAsync(input.MessageId);
        if (sessionId.HasValue)
        {
            await _entitlement.EnsureQuotaAsync(sessionId.Value);
        }

        ChatAgentTurnResultDto result;
        using (ChatAgentTurnRecording.SuppressInner())
        {
            result = await _inner.ContinueAsync(input);
        }

        if (sessionId.HasValue)
        {
            await RecordAsync(sessionId.Value, result);
        }

        return result;
    }

    private async Task RecordAsync(Guid sessionId, ChatAgentTurnResultDto result)
    {
        if (!result.RuntimeInvoked || _entitlement == null)
        {
            return;
        }

        await _entitlement.RecordCompletedTurnAsync(
            sessionId,
            result.InputTokens,
            result.OutputTokens,
            result.TotalTokens,
            result.ProviderName,
            result.WorkspaceName);
    }

    private async Task<Guid?> TryReadSessionAsync(Guid messageId)
    {
        if (_runs == null)
        {
            return null;
        }

        var messageKey = messageId.ToString("D");
        var runs = await _runs.GetListAsync(
            run => run.PendingApprovalIdempotencyKey == messageKey,
            includeDetails: false);
        var run = runs.FirstOrDefault();
        if (run == null || !ChatAgentSessionKeys.TryReadSession(run.RequestIdempotencyKey, out var sessionId))
        {
            return null;
        }

        return sessionId;
    }

    private static ChatAgentTurnResultDto Unavailable()
    {
        return new ChatAgentTurnResultDto
        {
            RuntimeInvoked = false,
            MissReason = "Chat agent runtime is unavailable."
        };
    }
}
