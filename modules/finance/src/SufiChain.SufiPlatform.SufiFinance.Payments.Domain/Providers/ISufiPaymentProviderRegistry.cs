namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface ISufiPaymentProviderRegistry
{
    /// <summary>True when the provider is composed and passes the host allow-list.</summary>
    bool IsEnabled(string key);

    /// <summary>True when the gateway environment passes the host allow-list.</summary>
    bool IsEnvironmentAllowed(GatewayEnvironment environment);

    ISufiPaymentProvider GetProvider(string key);

    ProviderDescriptor GetDescriptor(string key);

    /// <summary>Non-throwing lookup for history views of a provider that may be disabled.</summary>
    ProviderDescriptor? TryGetDescriptor(string key);

    IReadOnlyCollection<ProviderDescriptor> GetDescriptors();
}
