namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Messages;

/// <summary>
/// 9.4 (sufi-chain#340): an assistant turn is cancelled by the caller (stop, request abort,
/// circuit close), by app shutdown, or by an explicit positive
/// <c>AssistantTurnTimeoutSeconds</c>. The default of 0 arms no deadline.
/// </summary>
public static class ChatAssistantTurnCancellation
{
    public static CancellationTokenSource Create(
        CancellationToken applicationStopping,
        CancellationToken callerToken,
        int assistantTurnTimeoutSeconds)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(applicationStopping, callerToken);
        if (assistantTurnTimeoutSeconds > 0)
        {
            source.CancelAfter(TimeSpan.FromSeconds(assistantTurnTimeoutSeconds));
        }

        return source;
    }
}
