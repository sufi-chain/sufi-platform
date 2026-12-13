namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

/// <summary>
/// Bot API root and optional ForeignHost relay. The connector does not set an HTTP timeout.
/// </summary>
public class TelegramBotOptions
{
    public const string SectionName = "TelegramBot";

    public const string HttpClientName = "SufiComTelegramBot";

    /// <summary>Bot API root. The default is the public Bot API. Override it for a compatible host.</summary>
    public string ApiBaseUrl { get; set; } = "https://api.telegram.org";

    /// <summary>
    /// Bot API relay origin, with no path. When <c>ForeignHost:Enabled</c> is true this replaces
    /// <c>ForeignHost:BaseUrl</c> for every outbound Bot API call, including setWebhook.
    /// Payments and the TDLib user channel stay on their own base URLs.
    /// </summary>
    public string? RelayBaseUrl { get; set; }

    /// <summary>
    /// Public webhook URL template. Placeholders: <c>{bindingId}</c>, <c>{tenantId}</c>.
    /// The ForeignHost route has only <c>{bindingId}</c>. Empty leaves the binding saved and
    /// reports that setWebhook was not called. setWebhook runs on create, update, enable, and
    /// re-register, not at process startup.
    /// </summary>
    public string? WebhookUrl { get; set; }

    /// <summary>
    /// Inbound and outbound media cap in bytes. Zero means no extra cap.
    /// </summary>
    public long MaxMediaBytes { get; set; }
}
