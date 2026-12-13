using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed record ProviderParameterDescriptor(
    string Name,
    string DisplayName,
    GatewayParameterType Type,
    bool IsRequired = true,
    bool IsSecret = false);

public sealed class ProviderDescriptor
{
    public string Key { get; }
    public string DisplayName { get; }
    public string? Icon { get; }
    public bool SupportsRefund { get; }
    public bool IsSandboxOnly { get; }
    public IReadOnlyCollection<string> SupportedCurrencyCodes { get; }
    public IReadOnlyCollection<ProviderParameterDescriptor> Parameters { get; }

    public ProviderDescriptor(
        string key,
        string displayName,
        IEnumerable<string> supportedCurrencyCodes,
        IEnumerable<ProviderParameterDescriptor>? parameters = null,
        string? icon = null,
        bool supportsRefund = false,
        bool isSandboxOnly = false)
    {
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), SufiFinancePaymentsConsts.ProviderKeyLength);
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), SufiFinancePaymentsConsts.GatewayNameLength);
        Icon = icon;
        SupportsRefund = supportsRefund;
        IsSandboxOnly = isSandboxOnly;
        SupportedCurrencyCodes = supportedCurrencyCodes
            .Select(code => code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        Parameters = parameters?.ToArray() ?? [];
    }
}
