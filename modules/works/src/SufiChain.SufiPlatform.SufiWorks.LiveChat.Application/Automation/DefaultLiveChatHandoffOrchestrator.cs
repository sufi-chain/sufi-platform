using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Services;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;

/// <summary>
/// Default (rule-based, stateless) handoff orchestrator. Applies the inbox
/// <see cref="LiveChatInboxPolicy.InitialHandoffMode"/> on a new session and falls back
/// to <see cref="HandoffMode.Waiting"/> when the chosen strategy cannot be honored.
/// An Elsa wrapper can replace this via <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public class DefaultLiveChatHandoffOrchestrator : SufiApplicationService, ILiveChatHandoffOrchestrator, ITransientDependency
{
    private readonly ILiveChatHandoffService _handoffService;
    private readonly LiveChatPresenceService _presenceService;
    private readonly ILiveChatAiPolicyGate _aiPolicyGate;

    public DefaultLiveChatHandoffOrchestrator(
        ILiveChatHandoffService handoffService,
        LiveChatPresenceService presenceService,
        ILiveChatAiPolicyGate aiPolicyGate)
    {
        _handoffService = handoffService;
        _presenceService = presenceService;
        _aiPolicyGate = aiPolicyGate;
    }

    public virtual async Task OnSessionCreatedAsync(LiveChatHandoffContext context, CancellationToken cancellationToken = default)
    {
        switch (context.Inbox.InitialHandoffMode)
        {
            case LiveChatInitialHandoffMode.StartWithAi:
                await ApplyStartWithAiAsync(context, cancellationToken);
                break;

            case LiveChatInitialHandoffMode.StartWithAgent:
                await ApplyStartWithAgentAsync(context, cancellationToken);
                break;

            case LiveChatInitialHandoffMode.StartWithQueue:
            default:
                // Session already Waiting on creation; nothing to do.
                break;
        }
    }

    /// <summary>
    /// Hand to AI when the policy gate allows it and a workspace resolves. The gate
    /// rules out anonymous/feature/setting denials before a hooshvare call; a deny keeps
    /// the session in <see cref="HandoffMode.Waiting"/> (the safe fallback).
    /// Workspace spend is enforced by the hooshvare runtime guardrails. Here we only
    /// move the handoff mode.
    /// </summary>
    protected virtual async Task ApplyStartWithAiAsync(LiveChatHandoffContext context, CancellationToken cancellationToken)
    {
        Logger.LogDebug(
            "LiveChat initial AI handoff requested. SessionProfileId={SessionProfileId}, InboxId={InboxId}, ProjectId={ProjectId}, AiEnabled={AiEnabled}, DefaultAiHooshvareId={DefaultAiHooshvareId}, EffectiveWorkspaceId={WorkspaceId}, EffectiveWorkspaceName={WorkspaceName}",
            context.SessionProfileId,
            context.InboxId,
            context.ProjectId,
            context.Inbox.AiEnabled,
            context.Inbox.DefaultAiHooshvareId,
            context.Inbox.AiWorkspaceId,
            context.Inbox.AiWorkspaceDisplayName);

        if (!context.Inbox.AiEnabled)
        {
            Logger.LogDebug(
                "LiveChat initial AI handoff skipped because inbox AI is disabled. SessionProfileId={SessionProfileId}, InboxId={InboxId}",
                context.SessionProfileId,
                context.InboxId);
            return; // keep Waiting; AI not configured for this inbox.
        }

        // Phase 8.1 — anonymous/feature/setting gate. Deny ⇒ remain Waiting.
        var policy = await _aiPolicyGate.EvaluateAsync(context.IsAnonymous, context.Inbox, cancellationToken);
        if (!policy.Allowed)
        {
            Logger.LogInformation(
                "LiveChat initial AI handoff denied for session {SessionProfileId}. Reason={DenyReason}. Remaining in Waiting.",
                context.SessionProfileId, policy.DenyReason);
            return;
        }

        try
        {
            // Do not require the resolved workspace id here. After the hooshvare refactor the
            // application handoff service can resolve the current project/inbox hooshvare binding
            // just-in-time, so a stale policy snapshot must not block the AI handoff.
            await _handoffService.TransferToAiAsync(
                context.SessionProfileId,
                workspaceId: context.Inbox.AiWorkspaceId,
                cancellationToken: cancellationToken);

            Logger.LogDebug(
                "LiveChat initial AI handoff applied. SessionProfileId={SessionProfileId}, WorkspaceId={WorkspaceId}",
                context.SessionProfileId,
                context.Inbox.AiWorkspaceId);
        }
        catch (Exception ex)
        {
            // Guard denied or AI unavailable → remain in Waiting (safe fallback).
            Logger.LogWarning(
                ex,
                "LiveChat initial AI handoff failed. SessionProfileId={SessionProfileId}, InboxId={InboxId}, ProjectId={ProjectId}, WorkspaceId={WorkspaceId}",
                context.SessionProfileId,
                context.InboxId,
                context.ProjectId,
                context.Inbox.AiWorkspaceId);
        }
    }

    /// <summary>
    /// Assign the least-loaded online operator; fall back to Waiting when none online.
    /// (Least-load selection is enriched in Phase 9 application services; here we pick the
    /// first available online operator.)
    /// </summary>
    protected virtual async Task ApplyStartWithAgentAsync(LiveChatHandoffContext context, CancellationToken cancellationToken)
    {
        var onlineOperators = await _presenceService.GetOnlineOperatorsAsync(candidateOperatorIds: null, cancellationToken);
        if (onlineOperators.Count == 0)
        {
            return; // remain Waiting; a queue-warn worker (post-MVP) can notify later.
        }

        try
        {
            await _handoffService.TransferToOperatorAsync(
                context.SessionProfileId,
                onlineOperators[0],
                cancellationToken: cancellationToken);
        }
        catch
        {
            // Race: operator went offline between resolution and claim → remain Waiting.
        }
    }
}
