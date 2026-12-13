namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class SufiPaymentProviderOptions
{
    public IList<ProviderDescriptor> Descriptors { get; } = new List<ProviderDescriptor>();

    /// <summary>
    /// Composition default for <c>SufiFinance:Payments:EnabledProviders</c>. The registry
    /// uses this when the configuration key is absent. A Core (Staging/Production)
    /// composition sets the providers it enables (ZarinPal and the manual bank transfer);
    /// Development leaves it null so every composed provider stays resolvable.
    /// </summary>
    public IReadOnlyCollection<string>? DefaultEnabledProviders { get; set; }

    /// <summary>
    /// Composition default for <c>SufiFinance:Payments:AllowedEnvironments</c>. Null means
    /// every environment is allowed (Development). Production sets Production only and
    /// Staging sets Sandbox only.
    /// </summary>
    public IReadOnlyCollection<GatewayEnvironment>? DefaultAllowedEnvironments { get; set; }

    public void Add(ProviderDescriptor descriptor)
    {
        if (Descriptors.Any(item => string.Equals(item.Key, descriptor.Key, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Payment provider descriptor '{descriptor.Key}' is already registered.");
        }

        Descriptors.Add(descriptor);
    }
}
