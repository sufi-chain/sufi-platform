using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeProviderConfig : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string ProviderKey { get; private set; } = string.Empty;
    public ExchangeProviderKind ProviderKind { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public string ApiBaseUrl { get; private set; } = string.Empty;
    public Dictionary<string, string> Settings { get; private set; } = [];
    public List<string> SupportedPairs { get; private set; } = [];
    public int Priority { get; private set; }
    public int RefreshMinutes { get; private set; }
    public int MaxRateAgeMinutes { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? LastSuccessfulRefresh { get; private set; }
    public DateTime? LastTestedAt { get; private set; }
    public bool? LastTestSucceeded { get; private set; }
    public string? LastError { get; private set; }
    public int ConsecutiveFailures { get; private set; }

    protected ExchangeProviderConfig() { }

    public ExchangeProviderConfig(Guid id, Guid? tenantId, string providerKey, ExchangeProviderKind providerKind,
        string displayName, string apiBaseUrl) : base(id)
    {
        TenantId = tenantId;
        ProviderKey = Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey), SufiFinanceExchangeRatesConsts.ProviderKeyLength);
        ProviderKind = providerKind;
        Configure(displayName, apiBaseUrl, [], [], 10, 5, 15, false);
    }

    public void Configure(string displayName, string apiBaseUrl, Dictionary<string, string> settings,
        IEnumerable<string> supportedPairs, int priority, int refreshMinutes, int maxRateAgeMinutes, bool isActive)
    {
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), SufiFinanceExchangeRatesConsts.NameLength);
        ApiBaseUrl = ValidateApiBaseUrl(apiBaseUrl);
        Settings = new Dictionary<string, string>(settings, StringComparer.OrdinalIgnoreCase);
        SupportedPairs = supportedPairs.Select(NormalizePair).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        Priority = Math.Max(0, priority);
        RefreshMinutes = Math.Max(1, refreshMinutes);
        MaxRateAgeMinutes = Math.Max(1, maxRateAgeMinutes);
        IsActive = isActive;
    }

    public void RecordSuccess(DateTime at)
    {
        LastSuccessfulRefresh = at;
        LastTestedAt = at;
        LastTestSucceeded = true;
        LastError = null;
        ConsecutiveFailures = 0;
    }

    public void RecordTest(bool succeeded, DateTime at, string? error)
    {
        LastTestedAt = at;
        LastTestSucceeded = succeeded;
        LastError = Check.Length(error, nameof(error), SufiFinanceExchangeRatesConsts.ErrorLength);
        if (succeeded) ConsecutiveFailures = 0;
    }

    public void RecordFailure(DateTime at, string error)
    {
        LastTestedAt = at;
        LastTestSucceeded = false;
        LastError = Check.NotNullOrWhiteSpace(error, nameof(error), SufiFinanceExchangeRatesConsts.ErrorLength);
        ConsecutiveFailures++;
    }

    public bool Supports(string from, string to) =>
        SupportedPairs.Count == 0 || SupportedPairs.Contains($"{ExchangeRate.Normalize(from)}/{ExchangeRate.Normalize(to)}",
            StringComparer.OrdinalIgnoreCase);

    public static string NormalizePair(string pair)
    {
        var parts = pair.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? $"{ExchangeRate.Normalize(parts[0])}/{ExchangeRate.Normalize(parts[1])}" : pair.Trim().ToUpperInvariant();
    }

    private static string ValidateApiBaseUrl(string apiBaseUrl)
    {
        var value = Check.NotNullOrWhiteSpace(
            apiBaseUrl,
            nameof(apiBaseUrl),
            SufiFinanceExchangeRatesConsts.UrlLength);
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            uri.IsLoopback ||
            IsPrivateAddress(uri.Host))
        {
            throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidProviderUrl);
        }

        return uri.AbsoluteUri.TrimEnd('/');
    }

    private static bool IsPrivateAddress(string host)
    {
        if (!System.Net.IPAddress.TryParse(host, out var address))
        {
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                   host.EndsWith(".local", StringComparison.OrdinalIgnoreCase);
        }

        var bytes = address.GetAddressBytes();
        return address.AddressFamily switch
        {
            System.Net.Sockets.AddressFamily.InterNetwork =>
                bytes[0] == 10 ||
                bytes[0] == 127 ||
                bytes[0] == 169 && bytes[1] == 254 ||
                bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
                bytes[0] == 192 && bytes[1] == 168,
            System.Net.Sockets.AddressFamily.InterNetworkV6 =>
                address.Equals(System.Net.IPAddress.IPv6Loopback) ||
                address.IsIPv6LinkLocal ||
                (bytes[0] & 0xfe) == 0xfc,
            _ => true
        };
    }
}
