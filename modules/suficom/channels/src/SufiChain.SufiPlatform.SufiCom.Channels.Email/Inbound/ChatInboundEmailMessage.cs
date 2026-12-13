using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class InboundEmailMessage
{
    public string MessageId { get; set; } = string.Empty;

    public string? InReplyTo { get; set; }

    public string? References { get; set; }

    public string FromAddress { get; set; } = string.Empty;

    public string? FromName { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;
}

public interface IInboundEmailClient
{
    Task ProcessUnreadAsync(
        EmailChannelConnectorRuntimeSettings settings,
        Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
        CancellationToken cancellationToken = default);

    Task TestConnectionAsync(
        EmailChannelConnectorRuntimeSettings settings,
        CancellationToken cancellationToken = default);
}
