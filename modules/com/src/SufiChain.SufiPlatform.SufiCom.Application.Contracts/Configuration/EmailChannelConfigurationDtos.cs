using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

public class EmailChannelConfigurationDto
{
    public bool Enabled { get; set; }

    public bool InboundEnabled { get; set; }

    public bool UsePlatformSmtp { get; set; } = true;

    public bool PlatformSmtpConfigured { get; set; }

    public string? EffectiveSmtpHost { get; set; }

    public int EffectiveSmtpPort { get; set; }

    public string? EffectiveFromAddress { get; set; }

    public string? DefaultFromAddress { get; set; }

    public string? ReplyToAddress { get; set; }

    public InboundEmailProtocol InboundProtocol { get; set; }

    public string? InboundHost { get; set; }

    public int InboundPort { get; set; }

    public bool InboundUseSsl { get; set; }

    public string? InboundUserName { get; set; }

    public bool HasInboundPassword { get; set; }

    public string? SmtpHost { get; set; }

    public int SmtpPort { get; set; }

    public bool SmtpUseSsl { get; set; }

    public string? SmtpUserName { get; set; }

    public bool HasSmtpPassword { get; set; }
}

public class UpdateEmailChannelConfigurationInput : IValidatableObject
{
    public bool Enabled { get; set; }

    public bool InboundEnabled { get; set; }

    public bool UsePlatformSmtp { get; set; } = true;

    public string? DefaultFromAddress { get; set; }

    public string? ReplyToAddress { get; set; }

    public InboundEmailProtocol InboundProtocol { get; set; }

    public string? InboundHost { get; set; }

    public int InboundPort { get; set; }

    public bool InboundUseSsl { get; set; }

    public string? InboundUserName { get; set; }

    public string? InboundPassword { get; set; }

    public string? SmtpHost { get; set; }

    public int SmtpPort { get; set; }

    public bool SmtpUseSsl { get; set; }

    public string? SmtpUserName { get; set; }

    public string? SmtpPassword { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var localizer = validationContext.GetService(typeof(IStringLocalizer<SufiComResource>)) as IStringLocalizer;
        string Text(string key, string fallback) =>
            localizer == null || localizer[key].ResourceNotFound ? fallback : localizer[key].Value;

        if (!string.IsNullOrWhiteSpace(ReplyToAddress) &&
            !new EmailAddressAttribute().IsValid(ReplyToAddress))
        {
            yield return new ValidationResult(
                Text("EmailConnector:InvalidReplyTo", "The Reply-To address is not a valid e-mail address."),
                [nameof(ReplyToAddress)]);
        }

        if (Enabled && !UsePlatformSmtp)
        {
            if (string.IsNullOrWhiteSpace(DefaultFromAddress) ||
                !new EmailAddressAttribute().IsValid(DefaultFromAddress))
            {
                yield return new ValidationResult(
                    Text("EmailConnector:FromAddressRequired", "A valid from address is required when using channel SMTP."),
                    [nameof(DefaultFromAddress)]);
            }

            if (string.IsNullOrWhiteSpace(SmtpHost))
            {
                yield return new ValidationResult(
                    Text("EmailConnector:SmtpHostRequired", "SMTP host is required when using channel SMTP."),
                    [nameof(SmtpHost)]);
            }

            if (SmtpPort is < 1 or > 65535)
            {
                yield return new ValidationResult(
                    Text("EmailConnector:SmtpPortInvalid", "SMTP port must be between 1 and 65535."),
                    [nameof(SmtpPort)]);
            }
        }

        if (Enabled && InboundEnabled)
        {
            if (InboundProtocol == InboundEmailProtocol.None)
            {
                yield return new ValidationResult(
                    Text("EmailConnector:InboundProtocolRequired", "Inbound protocol is required when inbound email is enabled."),
                    [nameof(InboundProtocol)]);
            }

            if (string.IsNullOrWhiteSpace(InboundHost))
            {
                yield return new ValidationResult(
                    Text("EmailConnector:InboundHostRequired", "Inbound host is required when inbound email is enabled."),
                    [nameof(InboundHost)]);
            }

            if (InboundPort is < 1 or > 65535)
            {
                yield return new ValidationResult(
                    Text("EmailConnector:InboundPortInvalid", "Inbound port must be between 1 and 65535."),
                    [nameof(InboundPort)]);
            }

            if (string.IsNullOrWhiteSpace(InboundUserName))
            {
                yield return new ValidationResult(
                    Text("EmailConnector:InboundUserNameRequired", "Inbound username is required when inbound email is enabled."),
                    [nameof(InboundUserName)]);
            }
        }
    }
}

public class TestOutboundEmailChannelInput
{
    [Required]
    [EmailAddress]
    public string RecipientAddress { get; set; } = string.Empty;
}

public class EmailChannelTestResultDto
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? Details { get; set; }

    public DateTime TestedAt { get; set; }
}

public interface IEmailChannelConfigurationAppService : IApplicationService
{
    Task<EmailChannelConfigurationDto> GetAsync();

    Task UpdateAsync(UpdateEmailChannelConfigurationInput input);

    Task<EmailChannelTestResultDto> TestOutboundAsync(TestOutboundEmailChannelInput input);

    Task<EmailChannelTestResultDto> TestInboundAsync();
}

public interface IEmailChannelConnectionTester
{
    Task TestOutboundAsync(string recipientAddress, CancellationToken cancellationToken = default);

    Task TestInboundAsync(CancellationToken cancellationToken = default);
}

public class EmailInboundThreadMatch
{
    public Guid? OwningTenantId { get; set; }

    public string ExternalThreadId { get; set; } = string.Empty;

    public bool FoundExisting { get; set; }
}

public interface IEmailInboundThreadResolver
{
    Task<string> ResolveExternalThreadIdAsync(
        Guid? tenantId,
        string messageId,
        string? inReplyTo,
        string? references,
        CancellationToken cancellationToken = default);

    async Task<EmailInboundThreadMatch> ResolveOwnerAsync(
        Guid? tenantId,
        string messageId,
        string? inReplyTo,
        string? references,
        CancellationToken cancellationToken = default)
    {
        return new EmailInboundThreadMatch
        {
            FoundExisting = false,
            OwningTenantId = tenantId,
            ExternalThreadId = await ResolveExternalThreadIdAsync(
                tenantId,
                messageId,
                inReplyTo,
                references,
                cancellationToken)
        };
    }
}
