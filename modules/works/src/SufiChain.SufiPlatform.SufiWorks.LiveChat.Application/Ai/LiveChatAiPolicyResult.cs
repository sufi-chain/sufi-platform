namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

/// <summary>
/// Outcome of the LiveChat AI policy gate. When <see cref="Allowed"/> is false,
/// <see cref="DenyReason"/> is a stable machine token surfaced to operators / audit.
/// </summary>
public sealed record LiveChatAiPolicyResult
{
    public required bool Allowed { get; init; }

    /// <summary>Stable deny token (e.g. <c>AiHandoffFeatureOff</c>, <c>AnonymousAiDisabled</c>).</summary>
    public string? DenyReason { get; init; }

    public static LiveChatAiPolicyResult Allow() => new() { Allowed = true };

    public static LiveChatAiPolicyResult Deny(string reason) => new() { Allowed = false, DenyReason = reason };
}
