using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Search;
using MimeKit;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Inbound;

public class MailKitInboundEmailClient : IInboundEmailClient, ITransientDependency
{
    public virtual async Task ProcessUnreadAsync(
        EmailChannelConnectorRuntimeSettings settings,
        Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
        CancellationToken cancellationToken = default)
    {
        switch (settings.InboundProtocol)
        {
            case InboundEmailProtocol.Imap:
                await ProcessFromImapAsync(settings, processMessageAsync, cancellationToken);
                break;
            case InboundEmailProtocol.Pop3:
                await ProcessFromPop3Async(settings, processMessageAsync, cancellationToken);
                break;
        }
    }

    public virtual async Task TestConnectionAsync(
        EmailChannelConnectorRuntimeSettings settings,
        CancellationToken cancellationToken = default)
    {
        switch (settings.InboundProtocol)
        {
            case InboundEmailProtocol.Imap:
                using (var client = new ImapClient())
                {
                    await ConnectAsync(client, settings, cancellationToken);
                    await client.DisconnectAsync(true, cancellationToken);
                }

                break;
            case InboundEmailProtocol.Pop3:
                using (var client = new Pop3Client())
                {
                    await ConnectAsync(client, settings, cancellationToken);
                    await client.DisconnectAsync(true, cancellationToken);
                }

                break;
            default:
                throw new InvalidOperationException("Inbound email protocol is not configured.");
        }
    }

    protected virtual async Task ProcessFromImapAsync(
        EmailChannelConnectorRuntimeSettings settings,
        Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
        CancellationToken cancellationToken)
    {
        using var client = new ImapClient();
        await ConnectAsync(client, settings, cancellationToken);
        await client.Inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);

        var unreadIds = await client.Inbox.SearchAsync(SearchQuery.NotSeen, cancellationToken);
        foreach (var uid in unreadIds)
        {
            var mimeMessage = await client.Inbox.GetMessageAsync(uid, cancellationToken);
            await processMessageAsync(MapMessage(mimeMessage), cancellationToken);
            await client.Inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);
        }

        await client.DisconnectAsync(true, cancellationToken);
    }

    protected virtual async Task ProcessFromPop3Async(
        EmailChannelConnectorRuntimeSettings settings,
        Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
        CancellationToken cancellationToken)
    {
        using var client = new Pop3Client();
        await ConnectAsync(client, settings, cancellationToken);

        // Delete from the end so a removed message does not shift the next unread index.
        for (var index = client.Count - 1; index >= 0; index--)
        {
            var mimeMessage = await client.GetMessageAsync(index, cancellationToken);
            await processMessageAsync(MapMessage(mimeMessage), cancellationToken);
            await client.DeleteMessageAsync(index, cancellationToken);
        }

        await client.DisconnectAsync(true, cancellationToken);
    }

    protected virtual async Task ConnectAsync(ImapClient client, EmailChannelConnectorRuntimeSettings settings, CancellationToken cancellationToken)
    {
        await client.ConnectAsync(settings.InboundHost!, settings.InboundPort, settings.InboundUseSsl, cancellationToken);
        await client.AuthenticateAsync(settings.InboundUserName!, settings.InboundPassword!, cancellationToken);
    }

    protected virtual async Task ConnectAsync(Pop3Client client, EmailChannelConnectorRuntimeSettings settings, CancellationToken cancellationToken)
    {
        await client.ConnectAsync(settings.InboundHost!, settings.InboundPort, settings.InboundUseSsl, cancellationToken);
        await client.AuthenticateAsync(settings.InboundUserName!, settings.InboundPassword!, cancellationToken);
    }

    protected virtual InboundEmailMessage MapMessage(MimeMessage mimeMessage)
    {
        return new InboundEmailMessage
        {
            MessageId = EmailThreadResolver.NormalizeMessageId(mimeMessage.MessageId),
            InReplyTo = EmailThreadResolver.NormalizeMessageId(mimeMessage.InReplyTo),
            References = mimeMessage.References?.ToString(),
            FromAddress = mimeMessage.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty,
            FromName = mimeMessage.From.Mailboxes.FirstOrDefault()?.Name,
            Subject = mimeMessage.Subject ?? string.Empty,
            Body = mimeMessage.TextBody ?? mimeMessage.HtmlBody ?? string.Empty
        };
    }
}
