using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class TicketAgentReplyMailer : ITicketAgentReplyMailer, ITransientDependency
{
    protected ITicketEmailConnectorSettingsReader Settings { get; }
    protected IOutboundEmailSender Sender { get; }

    public TicketAgentReplyMailer(
        ITicketEmailConnectorSettingsReader settings,
        IOutboundEmailSender sender)
    {
        Settings = settings;
        Sender = sender;
    }

    public virtual async Task<string> SendAsync(TicketAgentReplyMail mail, CancellationToken cancellationToken = default)
    {
        var settings = await Settings.GetAsync(cancellationToken);
        if (!settings.IsOutboundConfigured || mail.To.IsNullOrWhiteSpace())
        {
            throw new BusinessException(TicketAgentReplyMail.OutboundNotConfigured);
        }

        return await Sender.SendAsync(
            settings,
            mail.To,
            mail.Subject,
            mail.Body,
            settings.ReplyToAddress,
            mail.InReplyToMessageId,
            mail.References ?? mail.InReplyToMessageId,
            cancellationToken: cancellationToken);
    }
}
