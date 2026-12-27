using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// Centralized AI policy gate. Decides whether AI may handle a session *at all*, before any
/// hooshvare runtime call. Encapsulates the anonymous policy, the edition feature, and the
/// inbox AI flags. Workspace spend is enforced later by
/// <c>IWorkspaceGuardrailService.EnsureCanExecuteAsync</c> inside the hooshvare runtime.
/// This gate only rules out AI early so we never start a provider call.
/// </summary>
public interface ILiveChatAiPolicyGate
{
    /// <summary>
    /// Evaluates whether AI is permitted for a session whose anonymity is
    /// <paramref name="isAnonymous"/> under <paramref name="inbox"/>. Anonymous
    /// sessions additionally require
    /// <c>Chat.Ai.RequireOperatorForAnonymousHandoff == false</c>, unless the inbox is
    /// explicitly configured with <see cref="LiveChatInitialHandoffMode.StartWithAi"/>.
    /// </summary>
    /// <remarks>
    /// Takes the anonymity flag (not the full aggregate) so both the handoff orchestrator
    /// (which only has <c>LiveChatHandoffContext</c>) and the AI reply handler (which has
    /// the loaded <c>LiveChatSessionProfile</c>) can call it without extra lookups.
    /// </remarks>
    Task<LiveChatAiPolicyResult> EvaluateAsync(
        bool isAnonymous,
        LiveChatInboxPolicy inbox,
        CancellationToken cancellationToken = default);
}
