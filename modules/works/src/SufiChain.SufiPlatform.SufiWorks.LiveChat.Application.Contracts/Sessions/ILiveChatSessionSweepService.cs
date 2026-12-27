namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

/// <summary>
/// Closes stale (idle) open LiveChat sessions in bulk. Drives both the periodic
/// <c>LiveChatSessionSweepWorker</c> (default idle cutoffs from <see cref="LiveChatConsts"/>)
/// and the admin "close open sessions" console action (close-all). Closes each session
/// through the existing <c>ILiveChatHandoffService.CloseAsync</c> +
/// <c>ILiveChatChatIntegration.CloseChatSessionAsync</c> path so visitor/operator realtime
/// sync and audit/ETO emission work unchanged.
/// </summary>
public interface ILiveChatSessionSweepService
{
    /// <summary>
    /// Closes open sessions whose last activity predates the supplied cutoffs and returns
    /// the number actually closed. Resolves null cutoffs to the configured idle thresholds.
    /// </summary>
    Task<CloseStaleSessionsResultDto> CloseStaleSessionsAsync(CloseStaleSessionsInput input, CancellationToken cancellationToken = default);
}
