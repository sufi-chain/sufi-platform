
namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;

/// <summary>
/// Sole dispatch point for LiveChat handoff automation. Application services call only
/// this interface for the initial-strategy decision on a new session; the domain
/// handoff engine is never called directly for automation. An Elsa-backed orchestrator
/// can replace the default implementation via <c>[Dependency(ReplaceServices = true)]</c>
/// without changing domain or application code.
/// </summary>
public interface ILiveChatHandoffOrchestrator
{
    /// <summary>
    /// Decides the initial handoff mode for a freshly-created session based on the inbox
    /// <c>LiveChatInboxPolicy.InitialHandoffMode</c> and applies it (queue / AI /
    /// agent). Falls back to <c>HandoffMode.Waiting</c> when the chosen strategy
    /// cannot be honored (e.g. AI unavailable, no agent online).
    /// </summary>
    Task OnSessionCreatedAsync(LiveChatHandoffContext context, CancellationToken cancellationToken = default);
}
