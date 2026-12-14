using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class TicketInboundEmailProcessor : ITransientDependency
{
    protected IInboundEmailClient InboundEmailClient { get; }
    protected ITicketEmailIntake TicketEmailIntake { get; }

    public TicketInboundEmailProcessor(
        IInboundEmailClient inboundEmailClient,
        ITicketEmailIntake ticketEmailIntake)
    {
        InboundEmailClient = inboundEmailClient;
        TicketEmailIntake = ticketEmailIntake;
    }

    public virtual async Task ProcessAsync(
        TicketEmailConnectorRuntimeSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (!settings.IsInboundConfigured)
        {
            return;
        }

        await InboundEmailClient.ProcessUnreadAsync(
            settings,
            async (email, messageCancellationToken) =>
            {
                if (email.MessageId.IsNullOrWhiteSpace() || email.FromAddress.IsNullOrWhiteSpace())
                {
                    throw new InvalidOperationException(
                        "Inbound email is missing the required Message-Id or sender address.");
                }

                await TicketEmailIntake.IngestAsync(
                    new TicketEmailInboundMessage
                    {
                        MessageId = email.MessageId,
                        InReplyTo = email.InReplyTo,
                        References = email.References,
                        Subject = email.Subject,
                        Body = email.Body,
                        FromAddress = email.FromAddress,
                        FromName = email.FromName,
                        ProjectId = settings.ProjectId
                    },
                    messageCancellationToken);
            },
            cancellationToken);
    }
}

public class NullTicketEmailIntake : ITicketEmailIntake, ITransientDependency
{
    public Task IngestAsync(TicketEmailInboundMessage message, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
