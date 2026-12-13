using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class EmailChannelConnectionTester : IEmailChannelConnectionTester, ITransientDependency
{
    protected IEmailChannelConnectorSettingsReader SettingsReader { get; }
    protected EmailSmtpSender SmtpSender { get; }
    protected IInboundEmailClient InboundEmailClient { get; }

    public EmailChannelConnectionTester(
        IEmailChannelConnectorSettingsReader settingsReader,
        EmailSmtpSender smtpSender,
        IInboundEmailClient inboundEmailClient)
    {
        SettingsReader = settingsReader;
        SmtpSender = smtpSender;
        InboundEmailClient = inboundEmailClient;
    }

    public virtual async Task TestOutboundAsync(
        string recipientAddress,
        CancellationToken cancellationToken = default)
    {
        var settings = await SettingsReader.GetAsync(cancellationToken);
        settings.Enabled = true;

        await SmtpSender.SendAsync(
            settings,
            recipientAddress,
            "SufiCom email connector test",
            "This message confirms that the SufiCom support mailbox can send outbound email.",
            cancellationToken: cancellationToken);
    }

    public virtual async Task TestInboundAsync(CancellationToken cancellationToken = default)
    {
        var settings = await SettingsReader.GetAsync(cancellationToken);
        settings.Enabled = true;
        settings.InboundEnabled = true;

        if (!settings.IsInboundConfigured)
        {
            throw new InvalidOperationException("Inbound email settings are not configured.");
        }

        await InboundEmailClient.TestConnectionAsync(settings, cancellationToken);
    }
}
