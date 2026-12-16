using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.SufiCom.BackgroundJobs;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Email;

/// <summary>
/// Base class for email sender implementations
/// </summary>
public abstract class EmailSenderBase : IEmailSender
{
    public MessageType MessageType => MessageType.Email;
    
    public ILogger<EmailSenderBase> Logger { get; set; }
    
    protected IEmailSenderConfiguration Configuration { get; }
    
    protected IBackgroundJobManager BackgroundJobManager { get; }

    protected EmailSenderBase(
        IEmailSenderConfiguration configuration,
        IBackgroundJobManager backgroundJobManager)
    {
        Configuration = configuration;
        BackgroundJobManager = backgroundJobManager;
        Logger = NullLogger<EmailSenderBase>.Instance;
    }

    public virtual async Task SendAsync(
        string to,
        string subject,
        string body,
        bool isBodyHtml = true,
        string? from = null,
        string? replyTo = null,
        IEnumerable<string>? cc = null,
        IEnumerable<string>? bcc = null,
        IEnumerable<MessageAttachment>? attachments = null,
        AdditionalMessageSendingArgs? additionalArgs = null)
    {
        if (additionalArgs?.QueueMessage == true)
        {
            await QueueAsync(to, subject, body, isBodyHtml, from, replyTo, cc, bcc, attachments, additionalArgs);
            return;
        }

        from ??= await Configuration.GetDefaultFromAddressAsync();
        var fromDisplayName = await ResolveFromDisplayNameAsync(additionalArgs);

        var mail = BuildMailMessage(to, subject, body, isBodyHtml, from, fromDisplayName, replyTo, cc, bcc, attachments);

        try
        {
            await SendEmailAsync(mail);
        }
        finally
        {
            mail.Dispose();
        }
    }

    public virtual async Task QueueAsync(
        string to,
        string subject,
        string body,
        bool isBodyHtml = true,
        string? from = null,
        string? replyTo = null,
        IEnumerable<string>? cc = null,
        IEnumerable<string>? bcc = null,
        IEnumerable<MessageAttachment>? attachments = null,
        AdditionalMessageSendingArgs? additionalArgs = null)
    {
        from ??= await Configuration.GetDefaultFromAddressAsync();

        await BackgroundJobManager.EnqueueAsync(
            new BackgroundEmailSendingJobArgs
            {
                To = to,
                Subject = subject,
                Body = body,
                IsBodyHtml = isBodyHtml,
                From = from,
                FromDisplayName = additionalArgs?.FromDisplayName,
                ReplyTo = replyTo,
                Cc = cc?.ToArray(),
                Bcc = bcc?.ToArray(),
                Attachments = attachments?.Select(a => new BackgroundEmailAttachment
                {
                    File = a.File,
                    FileName = a.FileName,
                    ContentType = a.ContentType,
                    ContentId = a.ContentId
                }).ToArray(),
                Priority = additionalArgs?.Priority ?? MessagePriority.Normal
            }
        );
    }

    protected virtual MailMessage BuildMailMessage(
        string to,
        string subject,
        string body,
        bool isBodyHtml,
        string from,
        string? fromDisplayName,
        string? replyTo,
        IEnumerable<string>? cc,
        IEnumerable<string>? bcc,
        IEnumerable<MessageAttachment>? attachments)
    {
        var mail = new MailMessage
        {
            From = CreateFromAddress(from, fromDisplayName),
            Subject = subject,
            Body = body,
            IsBodyHtml = isBodyHtml
        };

        mail.To.Add(to);

        if (!string.IsNullOrEmpty(replyTo))
        {
            mail.ReplyToList.Add(replyTo);
        }

        if (cc != null)
        {
            foreach (var address in cc)
            {
                mail.CC.Add(address);
            }
        }

        if (bcc != null)
        {
            foreach (var address in bcc)
            {
                mail.Bcc.Add(address);
            }
        }

        if (attachments != null)
        {
            foreach (var attachment in attachments)
            {
                var mailAttachment = new Attachment(
                    new System.IO.MemoryStream(attachment.File),
                    attachment.FileName,
                    attachment.ContentType
                );

                if (!string.IsNullOrEmpty(attachment.ContentId))
                {
                    mailAttachment.ContentId = attachment.ContentId;
                }

                mail.Attachments.Add(mailAttachment);
            }
        }

        return mail;
    }

    public const string PlaceholderFromDisplayName = "Application";

    public const string ProductFromDisplayName = "Sufi Platform";

    /// <summary>
    /// Inbox From name is the real SMTP display name, else the product name.
    /// "Application" is the framework placeholder and is never sent. The
    /// feature suffix (for example "Account") is not appended.
    /// </summary>
    protected virtual async Task<string?> ResolveFromDisplayNameAsync(AdditionalMessageSendingArgs? additionalArgs)
    {
        var applicationName = await Configuration.GetDefaultFromDisplayNameAsync();
        return CombineDisplayName(applicationName, additionalArgs?.FromDisplayName);
    }

    public static string CombineDisplayName(string? applicationName, string? featureName)
    {
        return UsefulFromDisplayName(applicationName)
            ?? ProductFromDisplayName;
    }

    public static string? UsefulFromDisplayName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return string.Equals(trimmed, PlaceholderFromDisplayName, StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }

    protected virtual MailAddress CreateFromAddress(string from, string? displayName)
    {
        return string.IsNullOrWhiteSpace(displayName)
            ? new MailAddress(from)
            : new MailAddress(from, displayName.Trim(), Encoding.UTF8);
    }

    /// <summary>
    /// Implement this method to send the email using your provider
    /// </summary>
    protected abstract Task SendEmailAsync(MailMessage mail);
}
