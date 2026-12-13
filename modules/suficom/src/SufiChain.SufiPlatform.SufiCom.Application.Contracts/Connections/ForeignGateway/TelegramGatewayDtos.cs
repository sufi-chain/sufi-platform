namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Result of a ForeignHost gateway operation, carrying the updated auth state so the Iran
/// host can keep the <c>TelegramConnection</c> aggregate in sync.
/// </summary>
public class TelegramGatewayResult
{
    public bool Succeeded { get; set; }

    /// <summary>Opaque TDLib session key returned by PrepareConnectionAsync; null otherwise.</summary>
    public string? ForeignSessionKey { get; set; }

    public TelegramAuthState AuthState { get; set; }

    public string? ExternalMessageId { get; set; }

    public string? ErrorCode { get; set; }

    public DateTime? FloodWaitUntil { get; set; }

    public bool SpamRestricted { get; set; }

    public string? FailureReason { get; set; }

    /// <summary>
    /// True when the ForeignHost verified the local TDLib session directory was wiped on
    /// disconnect (Phase 6). Iran records <c>LastWipedAt</c> when this is true.
    /// </summary>
    public bool SessionWiped { get; set; }
}

public class PrepareTelegramConnectionRequest
{
    public Guid ConnectionId { get; set; }

    public Guid? TenantId { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
}

public class SubmitTelegramCodeRequest
{
    public Guid ConnectionId { get; set; }

    public string Code { get; set; } = string.Empty;
}

public class SubmitTelegramPasswordRequest
{
    public Guid ConnectionId { get; set; }

    public string Password { get; set; } = string.Empty;
}

public class DisconnectTelegramRequest
{
    public Guid ConnectionId { get; set; }
}

public class SendTelegramOutboundRequest
{
    /// <summary>
    /// Iran-side Chat message id used as the ForeignHost idempotency key so a retry does not
    /// double-send (Phase 5).
    /// </summary>
    public Guid MessageId { get; set; }

    public Guid ConnectionId { get; set; }

    public string ExternalThreadId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? ReplyToExternalMessageId { get; set; }

    /// <summary>
    /// Media attachments resolved from the Chat FileManager. Each carries the file id plus a
    /// short-lived Iran-issued access token; the ForeignHost pulls bytes from the Iran
    /// FileManager using the token (no byte payloads cross the gateway boundary).
    /// </summary>
    public List<TelegramOutboundAttachment> Attachments { get; set; } = new();
}

/// <summary>
/// Outbound media reference passed through the Telegram foreign gateway.
/// </summary>
public class TelegramOutboundAttachment
{
    public Guid FileId { get; set; }

    public string? FileName { get; set; }

    public string? MimeType { get; set; }

    public long? Size { get; set; }

    /// <summary>Short-lived Iran-issued download token; the ForeignHost exchanges it for bytes.</summary>
    public string? AccessToken { get; set; }
}
