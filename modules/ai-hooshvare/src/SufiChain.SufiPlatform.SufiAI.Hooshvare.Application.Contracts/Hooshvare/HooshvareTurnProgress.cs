using System;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Well-known stages for live assistant turn progress (SignalR / UI status, not chat messages).
/// </summary>
public static class HooshvareTurnProgressStages
{
    public const string Preparing = "preparing";
    public const string SearchingKb = "searching_kb";
    public const string SearchingWeb = "searching_web";
    public const string CallingTool = "calling_tool";
    public const string ToolResult = "tool_result";
    public const string WritingReply = "writing_reply";
}

public static class HooshvareTurnProgressStatuses
{
    public const string Started = "started";
    public const string Succeeded = "succeeded";
    public const string Failed = "failed";
}

/// <summary>
/// Ephemeral progress event emitted during a hooshvare turn. Not persisted as a chat message.
/// </summary>
public class HooshvareTurnProgressDto
{
    public string Stage { get; set; } = HooshvareTurnProgressStages.Preparing;

    public string Status { get; set; } = HooshvareTurnProgressStatuses.Started;

    /// <summary>Original MCP registry name (for example, calendar.search_events), or the
    /// qualified kernel function name for non-MCP functions, when <see cref="Stage"/> is tool-related.</summary>
    public string? ToolName { get; set; }

    /// <summary>Optional short detail (e.g. retrieved chunk count).</summary>
    public string? Detail { get; set; }
}

/// <summary>
/// Ambient progress context (AsyncLocal). Chat sets a session scope; the runtime can instead
/// target a transient turn owned by the current user. MCP/RAG callbacks use the same reporter.
/// </summary>
public interface IHooshvareTurnProgressAccessor
{
    HooshvareTurnProgressScope? Current { get; }

    IDisposable Begin(Guid? chatSessionId, Guid? tenantId = null);

    /// <summary>Targets one transient turn owned by the authenticated user and tenant.</summary>
    IDisposable BeginTurn(Guid turnId, Guid userId, Guid? tenantId = null);
}

public sealed class HooshvareTurnProgressScope
{
    public HooshvareTurnProgressScope(Guid? chatSessionId, Guid? tenantId, Guid? turnId = null, Guid? userId = null)
    {
        ChatSessionId = chatSessionId;
        TenantId = tenantId;
        TurnId = turnId;
        UserId = userId;
    }

    public Guid? ChatSessionId { get; }

    public Guid? TenantId { get; }

    public Guid? TurnId { get; }

    public Guid? UserId { get; }
}

/// <summary>
/// Optional sink for turn progress. Default is a no-op; chat replaces it to broadcast via SignalR.
/// </summary>
public interface IHooshvareTurnProgressReporter
{
    Task ReportAsync(HooshvareTurnProgressDto progress, CancellationToken cancellationToken = default);
}
