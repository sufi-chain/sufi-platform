using SufiChain.SufiPlatform.SufiCom;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;

public class EmailChannelConnectorRuntimeSettings
{
    public bool Enabled { get; set; }

    public bool InboundEnabled { get; set; }

    public bool UsePlatformSmtp { get; set; }

    public string? DefaultFromAddress { get; set; }

    /// <summary>
    /// Fallback inbox title when a send does not pass its own name.
    /// </summary>
    public string? DefaultFromDisplayName { get; set; }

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

    public string? SmtpDomain { get; set; }

    public bool SmtpUseDefaultCredentials { get; set; }

    public bool IsOutboundConfigured =>
        Enabled &&
        !DefaultFromAddress.IsNullOrWhiteSpace() &&
        !SmtpHost.IsNullOrWhiteSpace() &&
        SmtpPort > 0;

    /// <summary>
    /// SufiCom.Email.Channel. Inbound polling uses this feature, not SufiCom.Email.Enable.
    /// </summary>
    public bool InboundChannelFeatureEnabled { get; set; } = true;

    public bool IsInboundConfigured =>
        InboundChannelFeatureEnabled &&
        Enabled &&
        InboundEnabled &&
        InboundProtocol != InboundEmailProtocol.None &&
        !InboundHost.IsNullOrWhiteSpace() &&
        InboundPort > 0 &&
        !InboundUserName.IsNullOrWhiteSpace() &&
        !InboundPassword.IsNullOrWhiteSpace();
}

public interface IEmailChannelConnectorSettingsReader
{
    Task<EmailChannelConnectorRuntimeSettings> GetAsync(CancellationToken cancellationToken = default);
}
