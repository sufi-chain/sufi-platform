using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

public interface IForeignHostTelegramAppService : IApplicationService
{
    Task<ForeignHostResult> PrepareAsync(ForeignHostPrepareRequest input);

    Task<ForeignHostResult> SubmitPhoneAsync(ForeignHostPrepareRequest input);

    Task<ForeignHostResult> SubmitCodeAsync(ForeignHostCodeRequest input);

    Task<ForeignHostResult> SubmitPasswordAsync(ForeignHostPasswordRequest input);

    Task<ForeignHostResult> SendAsync(ForeignHostSendRequest input);

    Task<ForeignHostResult> DisconnectAsync(ForeignHostDisconnectRequest input);

    Task<ForeignHostResult> GetHealthAsync(ForeignHostHealthRequest input);
}

public class ForeignHostPrepareRequest
{
    public Guid ConnectionId { get; set; }

    public Guid? TenantId { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;
}

public class ForeignHostCodeRequest
{
    public Guid ConnectionId { get; set; }

    public string Code { get; set; } = string.Empty;
}

public class ForeignHostPasswordRequest
{
    public Guid ConnectionId { get; set; }

    public string Password { get; set; } = string.Empty;
}

public class ForeignHostDisconnectRequest
{
    public Guid ConnectionId { get; set; }
}

public class ForeignHostHealthRequest
{
    public Guid ConnectionId { get; set; }
}

public class ForeignHostSendRequest
{
    public Guid MessageId { get; set; }

    public Guid ConnectionId { get; set; }

    public string ExternalThreadId { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? ReplyToExternalMessageId { get; set; }

    public List<ForeignHostOutboundAttachment> Attachments { get; set; } = new();
}

public class ForeignHostOutboundAttachment
{
    public Guid FileId { get; set; }

    public string? FileName { get; set; }

    public string? MimeType { get; set; }

    public long? Size { get; set; }

    public string? AccessToken { get; set; }
}

public class ForeignHostResult
{
    public bool Succeeded { get; set; }

    public string? ForeignSessionKey { get; set; }

    public string? AuthState { get; set; }

    public string? ExternalMessageId { get; set; }

    public string? ErrorCode { get; set; }

    public DateTime? FloodWaitUntil { get; set; }

    public bool SpamRestricted { get; set; }

    public string? FailureReason { get; set; }

    public bool SessionWiped { get; set; }
}
