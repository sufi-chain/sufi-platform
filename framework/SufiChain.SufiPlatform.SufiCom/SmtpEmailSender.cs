using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Volo.Abp.BackgroundJobs;
using SufiChain.SufiPlatform.SufiCom.Email;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.SufiCom.Smtp;

/// <summary>
/// SMTP email sender implementation
/// </summary>
public class SmtpEmailSender : EmailSenderBase, ISmtpEmailSender, ITransientDependency
{
    protected ISettingProvider SettingProvider { get; }

    public SmtpEmailSender(
        IEmailSenderConfiguration configuration,
        IBackgroundJobManager backgroundJobManager,
        ISettingProvider settingProvider)
        : base(configuration, backgroundJobManager)
    {
        SettingProvider = settingProvider;
    }

    protected override async Task SendEmailAsync(MailMessage mail)
    {
        var host = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpHost);
        if (string.IsNullOrEmpty(host))
        {
            Logger.LogWarning("SMTP Host is not configured. Email will not be sent.");
            return;
        }

        if (!TryReadPort(await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpPort), out var port) ||
            !TryReadBoolean(await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpEnableSsl), defaultValue: false, out var enableSsl) ||
            !TryReadBoolean(await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpUseDefaultCredentials), defaultValue: true, out var useDefaultCredentials))
        {
            Logger.LogWarning("SMTP port, SSL, or default-credentials setting is invalid. Email will not be sent.");
            return;
        }
        var userName = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpUserName);
        var password = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpPassword);
        var domain = await SettingProvider.GetOrNullAsync(SufiComSenderSettingNames.Email.SmtpDomain);

        using var smtpClient = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl,
            UseDefaultCredentials = useDefaultCredentials
        };

        if (!useDefaultCredentials && !string.IsNullOrEmpty(userName))
        {
            smtpClient.Credentials = string.IsNullOrEmpty(domain)
                ? new NetworkCredential(userName, password)
                : new NetworkCredential(userName, password, domain);
        }

        await smtpClient.SendMailAsync(mail);

        Logger.LogInformation("Email sent successfully to {RecipientCount} recipient(s) via SMTP", mail.To.Count);
    }

    public static bool TryReadPort(string? value, out int port)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            port = 25;
            return true;
        }

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out port) &&
               port is > 0 and <= 65535;
    }

    public static bool TryReadBoolean(string? value, bool defaultValue, out bool result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = defaultValue;
            return true;
        }

        return bool.TryParse(value, out result);
    }
}
