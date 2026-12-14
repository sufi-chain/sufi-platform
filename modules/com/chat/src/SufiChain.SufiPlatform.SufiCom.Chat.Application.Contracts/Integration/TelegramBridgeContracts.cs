using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Integration;

public interface ITelegramBridgeIntegrationService : IApplicationService
{
    Task<IngestTelegramBridgeResult> IngestAsync(IngestTelegramBridgeInput input);

    Task UpdateStatusAsync(UpdateTelegramBridgeStatusInput input);
}

public class IngestTelegramBridgeInput
{
    public Guid ConnectionId { get; set; }

    public string? ForeignSessionKey { get; set; }

    public string ExternalThreadId { get; set; } = string.Empty;

    public string? ExternalMessageId { get; set; }

    public string? InReplyToExternalMessageId { get; set; }

    public string? Body { get; set; }

    public string? Title { get; set; }

    public string? ParticipantName { get; set; }

    public string? ParticipantAddress { get; set; }

    public string? AnonymousVisitorId { get; set; }

    public List<TelegramInboundAttachment>? Attachments { get; set; }
}

public class TelegramInboundAttachment
{
    public string? ExternalFileId { get; set; }

    public string? FileName { get; set; }

    public string? MimeType { get; set; }

    public string? ContentBase64 { get; set; }
}

public class IngestTelegramBridgeResult
{
    public Guid SessionId { get; set; }

    public Guid MessageId { get; set; }

    public bool CreatedNewSession { get; set; }
}

public class UpdateTelegramBridgeStatusInput
{
    public Guid ConnectionId { get; set; }

    public string? ForeignSessionKey { get; set; }

    public string? AuthState { get; set; }

    public string? ErrorCode { get; set; }

    public DateTime? FloodWaitUntil { get; set; }

    public bool SpamRestricted { get; set; }
}
