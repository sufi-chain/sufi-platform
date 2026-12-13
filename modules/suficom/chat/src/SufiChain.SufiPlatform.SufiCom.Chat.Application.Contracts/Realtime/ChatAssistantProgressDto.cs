using System;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

/// <summary>
/// Ephemeral assistant-turn progress pushed over SignalR (not a persisted chat message).
/// Stage/status values mirror <c>HooshvareTurnProgressStages</c> / <c>HooshvareTurnProgressStatuses</c>.
/// </summary>
public class ChatAssistantProgressDto
{
    /// <summary>Present for a transient hooshvare turn without a persisted chat session.</summary>
    public Guid? TurnId { get; set; }

    public Guid SessionId { get; set; }

    public Guid? TenantId { get; set; }

    public string Stage { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ToolName { get; set; }

    public string? Detail { get; set; }

    public DateTime OccurredAt { get; set; }
}
