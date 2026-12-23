using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using SufiChain.SufiPlatform.SufiCom.Localization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class EmailChannelConnectionTester : IEmailChannelConnectionTester, ITransientDependency
{
    protected IEmailChannelConnectorSettingsReader SettingsReader { get; }
    protected EmailSmtpSender SmtpSender { get; }
    protected IInboundEmailClient InboundEmailClient { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public EmailChannelConnectionTester(
        IEmailChannelConnectorSettingsReader settingsReader,
        EmailSmtpSender smtpSender,
        IInboundEmailClient inboundEmailClient,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingsReader = settingsReader;
        SmtpSender = smtpSender;
        InboundEmailClient = inboundEmailClient;
        Localizer = localizer;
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
            Localizer["EmailConnector:TestSubject"],
            Localizer["EmailConnector:TestBody"],
            cancellationToken: cancellationToken);
    }

    public virtual async Task TestInboundAsync(CancellationToken cancellationToken = default)
    {
        var settings = await SettingsReader.GetAsync(cancellationToken);
        settings.Enabled = true;
        settings.InboundEnabled = true;

        if (!settings.IsInboundConfigured)
        {
            throw new InvalidOperationException(Localizer["EmailConnector:InboundNotConfigured"]);
        }

        await InboundEmailClient.TestConnectionAsync(settings, cancellationToken);
    }
}
