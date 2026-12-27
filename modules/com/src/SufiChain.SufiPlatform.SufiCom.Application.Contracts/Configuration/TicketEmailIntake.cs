namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class TicketEmailInboundMessage
{
    public string MessageId { get; set; } = string.Empty;

    public string? InReplyTo { get; set; }

    public string? References { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;

    public string? FromName { get; set; }

    public Guid? ProjectId { get; set; }
}

/// <summary>
/// Creates a HelpDesk ticket from an inbound mailbox message. HelpDesk replaces the null implementation.
/// </summary>
public interface ITicketEmailIntake
{
    Task IngestAsync(TicketEmailInboundMessage message, CancellationToken cancellationToken = default);
}

public class TicketAgentReplyMail
{
    public const string OutboundNotConfigured = "SufiChain.SufiPlatform.SufiWorks.Ticketing:TicketEmailOutboundNotConfigured";

    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? InReplyToMessageId { get; set; }

    public string? References { get; set; }
}

public interface ITicketAgentReplyMailer
{
    Task<string> SendAsync(TicketAgentReplyMail mail, CancellationToken cancellationToken = default);
}
