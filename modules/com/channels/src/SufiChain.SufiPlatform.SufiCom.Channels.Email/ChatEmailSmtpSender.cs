using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Email;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public interface IOutboundEmailSender
{
    Task<string> SendAsync(
        EmailChannelConnectorRuntimeSettings settings,
        string to,
        string subject,
        string body,
        string? replyToAddress = null,
        string? inReplyToMessageId = null,
        string? threadMessageId = null,
        string? fromDisplayName = null,
        string? htmlBody = null,
        CancellationToken cancellationToken = default);
}

public class EmailSmtpSender : IOutboundEmailSender, ITransientDependency
{
    public ILogger<EmailSmtpSender> Logger { get; set; } = null!;

    public virtual async Task<string> SendAsync(
        EmailChannelConnectorRuntimeSettings settings,
        string to,
        string subject,
        string body,
        string? replyToAddress = null,
        string? inReplyToMessageId = null,
        string? threadMessageId = null,
        string? fromDisplayName = null,
        string? htmlBody = null,
        CancellationToken cancellationToken = default)
    {
        if (!settings.IsOutboundConfigured)
        {
            throw new InvalidOperationException("Email connector outbound settings are not configured.");
        }

        var messageId = CreateMessageId(settings.DefaultFromAddress!);

        using var mail = new MailMessage
        {
            From = CreateFromAddress(
                settings.DefaultFromAddress!,
                EmailSenderBase.CombineDisplayName(settings.DefaultFromDisplayName, fromDisplayName)),
            Subject = subject,
            Body = body,
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8
        };

        if (!htmlBody.IsNullOrWhiteSpace())
        {
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(htmlBody, Encoding.UTF8, "text/html"));
        }

        mail.To.Add(to);

        if (!replyToAddress.IsNullOrWhiteSpace())
        {
            mail.ReplyToList.Add(replyToAddress);
        }
        else if (!settings.ReplyToAddress.IsNullOrWhiteSpace())
        {
            mail.ReplyToList.Add(settings.ReplyToAddress);
        }

        mail.Headers.Add("Message-ID", FormatMessageId(messageId));

        if (!inReplyToMessageId.IsNullOrWhiteSpace())
        {
            mail.Headers.Add("In-Reply-To", FormatMessageId(inReplyToMessageId));
        }

        if (!threadMessageId.IsNullOrWhiteSpace())
        {
            mail.Headers.Add("References", FormatMessageId(threadMessageId));
        }

        using var smtpClient = new SmtpClient(settings.SmtpHost!, settings.SmtpPort)
        {
            EnableSsl = settings.SmtpUseSsl,
            UseDefaultCredentials = settings.SmtpUseDefaultCredentials
        };

        if (!settings.SmtpUseDefaultCredentials && !settings.SmtpUserName.IsNullOrWhiteSpace())
        {
            smtpClient.Credentials = settings.SmtpDomain.IsNullOrWhiteSpace()
                ? new NetworkCredential(settings.SmtpUserName, settings.SmtpPassword)
                : new NetworkCredential(settings.SmtpUserName, settings.SmtpPassword, settings.SmtpDomain);
        }

        await smtpClient.SendMailAsync(mail, cancellationToken);
        Logger.LogInformation(
            "{Acceptance}",
            AcceptedBySmtp(settings.SmtpHost!, settings.SmtpPort, messageId, to));

        return messageId;
    }

    protected virtual MailAddress CreateFromAddress(string address, string? displayName)
    {
        return string.IsNullOrWhiteSpace(displayName)
            ? new MailAddress(address)
            : new MailAddress(address, displayName.Trim(), Encoding.UTF8);
    }

    protected virtual string CreateMessageId(string fromAddress)
    {
        var domain = fromAddress.Contains('@')
            ? fromAddress[(fromAddress.LastIndexOf('@') + 1)..]
            : "chat.local";

        return $"{Guid.NewGuid():N}@{domain}";
    }

    public static string AcceptedBySmtp(string host, int port, string messageId, string recipient) =>
        $"SMTP {host}:{port} accepted message {messageId} to {recipient}. SMTP acceptance is not mailbox delivery.";

    protected virtual string FormatMessageId(string messageId)
    {
        var tokens = messageId.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', tokens.Select(token =>
        {
            var normalized = EmailThreadResolver.NormalizeMessageId(token);
            return normalized.StartsWith('<') ? normalized : $"<{normalized}>";
        }));
    }
}
