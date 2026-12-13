namespace SufiChain.SufiPlatform.SufiCom.Outbound;

public class ForeignHostOutboundInput
{
    public string? Enabled { get; set; }

    public string? BaseUrl { get; set; }

    public string? PaymentsBaseUrl { get; set; }

    public string? BotRelayBaseUrl { get; set; }

    public string? SharedKey { get; set; }
}

public class ForeignHostOutboundDecision
{
    public bool TelegramRelay { get; set; }

    public bool BotRelay { get; set; }

    public bool PaymentRelay { get; set; }

    public string? TelegramBaseUrl { get; set; }

    public string? BotBaseUrl { get; set; }

    public string? PaymentBaseUrl { get; set; }

    public string? SharedKey { get; set; }
}

public interface IForeignHostOutboundTransport
{
    ForeignHostOutboundDecision Current { get; }
}

public static class ForeignHostOutboundSelector
{
    public static void ValidateTelegramRelay(ForeignHostOutboundInput input)
    {
        if (!IsEnabled(input.Enabled) || string.IsNullOrWhiteSpace(input.BaseUrl))
        {
            return;
        }

        if (!Uri.TryCreate(input.BaseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "ForeignHost:BaseUrl must be an absolute HTTPS URL when ForeignHost:Enabled is true.");
        }
    }

    public static ForeignHostOutboundDecision Decide(ForeignHostOutboundInput input)
    {
        var enabled = IsEnabled(input.Enabled);
        return new ForeignHostOutboundDecision
        {
            TelegramRelay = enabled && !string.IsNullOrWhiteSpace(input.BaseUrl),
            TelegramBaseUrl = input.BaseUrl,
            BotRelay = enabled && !string.IsNullOrWhiteSpace(input.BotRelayBaseUrl),
            BotBaseUrl = input.BotRelayBaseUrl,
            PaymentRelay = enabled && !string.IsNullOrWhiteSpace(input.PaymentsBaseUrl),
            PaymentBaseUrl = input.PaymentsBaseUrl,
            SharedKey = input.SharedKey
        };
    }

    private static bool IsEnabled(string? enabled) =>
        string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase);
}

public static class ForeignHostHttpTimeout
{
    public const string ConfigurationKey = "ForeignHost:HttpTimeoutSeconds";

    public static TimeSpan Resolve(string? value)
    {
        if (int.TryParse(value, out var seconds) && seconds > 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        return TimeSpan.FromSeconds(100);
    }
}
