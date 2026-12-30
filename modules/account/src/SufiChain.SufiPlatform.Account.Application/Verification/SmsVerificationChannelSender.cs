using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.Account.Templates;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Sms;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.Account;

/// <summary>
/// Sends verification codes via <see cref="ISmsSender.SendOtpAsync"/>, which uses the provider's transactional OTP route.
/// </summary>
public class SmsVerificationChannelSender : IVerificationChannelSender, ITransientDependency
{
    public VerificationDeliveryChannel Channel => VerificationDeliveryChannel.Sms;

    public ILogger<SmsVerificationChannelSender> Logger { get; set; } = NullLogger<SmsVerificationChannelSender>.Instance;

    protected ISmsSender SmsSender { get; }

    protected ITemplateRenderer TemplateRenderer { get; }

    protected IAppUrlProvider AppUrlProvider { get; }

    public SmsVerificationChannelSender(
        ISmsSender smsSender,
        ITemplateRenderer templateRenderer,
        IAppUrlProvider appUrlProvider)
    {
        SmsSender = smsSender;
        TemplateRenderer = templateRenderer;
        AppUrlProvider = appUrlProvider;
    }

    public virtual async Task SendAsync(VerificationMessage message)
    {
        var templateName = GetTemplateName(message.Purpose);

        var body = await TemplateRenderer.RenderAsync(
            templateName,
            new
            {
                code = message.Code,
                userName = message.UserName,
                appName = message.AppName
            });

        body = await AppendWebOtpOriginAsync(body, message);

        try
        {
            await SmsSender.SendOtpAsync(CreateOtpMessage(message, body));
        }
        catch (Exception ex)
        {
            // Delivery failures are logged and audited, never surfaced: the caller must not learn whether the recipient exists.
            Logger.LogError(
                "Verification SMS for purpose {Purpose} could not be sent. ExceptionType={ExceptionType}",
                message.Purpose,
                ex.GetType().Name);
        }
    }

    public static string AppendWebOtpOrigin(string body, string? rootUrl, string? code)
    {
        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(rootUrl) ||
            !Uri.TryCreate(rootUrl, UriKind.Absolute, out var uri) ||
            string.IsNullOrWhiteSpace(uri.Authority))
        {
            return body;
        }

        var originLine = "@" + uri.Authority + " #" + code.Trim();
        if (!string.IsNullOrEmpty(body) && body.Contains(originLine, StringComparison.Ordinal))
        {
            return body;
        }

        return (body ?? string.Empty).TrimEnd() + "\n\n" + originLine;
    }

    protected virtual async Task<string> AppendWebOtpOriginAsync(string body, VerificationMessage message)
    {
        try
        {
            var rootUrl = await AppUrlProvider.GetAppRootUrlAsync(message.AppName ?? string.Empty);
            return AppendWebOtpOrigin(body, rootUrl, message.Code);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                "WebOTP origin line could not be added for purpose {Purpose}. ExceptionType={ExceptionType}",
                message.Purpose,
                ex.GetType().Name);
            return body;
        }
    }

    public static OtpMessage CreateOtpMessage(VerificationMessage message, string body)
    {
        return new OtpMessage
        {
            Phone = message.Recipient,
            Code = message.Code ?? string.Empty,
            Purpose = ToOtpPurpose(message.Purpose),
            Content = body,
            AppName = message.AppName,
            IdempotencyKey = $"{message.Purpose}:{message.Recipient}:{Guid.NewGuid():N}"
        };
    }

    public static string ToOtpPurpose(VerificationPurpose purpose)
    {
        return purpose switch
        {
            VerificationPurpose.OtpLogin => OtpPurposes.Login,
            VerificationPurpose.OtpRegistration => OtpPurposes.Registration,
            VerificationPurpose.TwoFactorCode => OtpPurposes.TwoFactor,
            VerificationPurpose.PhoneConfirmation => OtpPurposes.PhoneConfirmation,
            _ => OtpPurposes.Verification
        };
    }

    protected virtual string GetTemplateName(VerificationPurpose purpose)
    {
        return purpose switch
        {
            VerificationPurpose.TwoFactorCode => AccountTemplates.TwoFactorCodeSms,
            VerificationPurpose.OtpLogin => AccountTemplates.OtpCodeSms,
            VerificationPurpose.OtpRegistration => AccountTemplates.OtpCodeSms,
            _ => AccountTemplates.VerificationCodeSms
        };
    }
}
