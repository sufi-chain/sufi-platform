using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class SufiPaymentProviderRegistry : ISufiPaymentProviderRegistry, ITransientDependency
{
    /// <summary>
    /// Host-level allow-list. When the key is absent the registry falls back to
    /// <see cref="SufiPaymentProviderOptions.DefaultEnabledProviders"/>, and when that is
    /// null too it keeps every composed provider resolvable (Development). Core
    /// compositions set ZarinPal and the manual bank-transfer provider.
    /// </summary>
    public const string EnabledProvidersConfigKey = "SufiFinance:Payments:EnabledProviders";

    /// <summary>
    /// Host environment allow-list. Staging sets <c>["Sandbox"]</c> and Production sets
    /// <c>["Production"]</c>, so a valid Sandbox gateway cannot be activated on production.
    /// Absent means every environment is allowed (Development).
    /// </summary>
    public const string AllowedEnvironmentsConfigKey = "SufiFinance:Payments:AllowedEnvironments";

    private readonly IReadOnlyDictionary<string, ISufiPaymentProvider> _providers;
    private readonly IReadOnlyDictionary<string, ProviderDescriptor> _descriptors;
    private readonly IReadOnlySet<string>? _enabledKeys;
    private readonly IReadOnlySet<GatewayEnvironment>? _allowedEnvironments;

    public SufiPaymentProviderRegistry(
        IEnumerable<ISufiPaymentProvider> providers,
        IOptions<SufiPaymentProviderOptions> options,
        IConfiguration configuration)
    {
        _providers = CreateProviderMap(providers);
        _descriptors = options.Value.Descriptors.ToDictionary(item => item.Key, StringComparer.OrdinalIgnoreCase);
        _enabledKeys = ResolveEnabledKeys(configuration, options.Value);
        _allowedEnvironments = ResolveAllowedEnvironments(configuration, options.Value);

        foreach (var provider in _providers)
        {
            if (!_descriptors.ContainsKey(provider.Key))
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.UnknownProvider)
                    .WithData("ProviderKey", provider.Key);
            }
        }
    }

    /// <summary>True when the provider is composed and passes the host allow-list.</summary>
    public virtual bool IsEnabled(string key) =>
        !string.IsNullOrWhiteSpace(key)
        && _providers.ContainsKey(key)
        && (_enabledKeys == null || _enabledKeys.Contains(key));

    /// <summary>True when the gateway environment passes the host allow-list.</summary>
    public virtual bool IsEnvironmentAllowed(GatewayEnvironment environment) =>
        _allowedEnvironments == null || _allowedEnvironments.Contains(environment);

    public virtual ISufiPaymentProvider GetProvider(string key)
    {
        if (!IsEnabled(key))
        {
            // A composed-but-disabled provider must not be distinguishable from an
            // unknown one: the allow-list is a security boundary, not a hint.
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnknownProvider).WithData("ProviderKey", key);
        }

        return _providers[key];
    }

    public virtual ProviderDescriptor GetDescriptor(string key)
    {
        if (!IsEnabled(key) || !_descriptors.TryGetValue(key, out var descriptor))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnknownProvider).WithData("ProviderKey", key);
        }

        return descriptor;
    }

    /// <summary>
    /// Non-throwing descriptor lookup. A disabled provider still has a descriptor, so
    /// read-only history (payments, invoices, reports) keeps rendering after a
    /// provider is removed from the allow-list.
    /// </summary>
    public virtual ProviderDescriptor? TryGetDescriptor(string key)
    {
        return !string.IsNullOrWhiteSpace(key) && _descriptors.TryGetValue(key, out var descriptor)
            ? descriptor
            : null;
    }

    public virtual IReadOnlyCollection<ProviderDescriptor> GetDescriptors() =>
        _descriptors
            .Where(item => _enabledKeys == null || _enabledKeys.Contains(item.Key))
            .Select(item => item.Value)
            .ToArray();

    private static IReadOnlySet<string>? ResolveEnabledKeys(
        IConfiguration configuration,
        SufiPaymentProviderOptions options)
    {
        var configured = configuration
            .GetSection(EnabledProvidersConfigKey)
            .Get<string[]>()
            ?.Where(key => !string.IsNullOrWhiteSpace(key))
            .Select(key => key.Trim())
            .ToArray();

        var source = configured is { Length: > 0 }
            ? configured
            : options.DefaultEnabledProviders?.Where(key => !string.IsNullOrWhiteSpace(key)).ToArray();

        // Null means "no allow-list": every composed provider stays resolvable (Development).
        return source is { Length: > 0 }
            ? new HashSet<string>(source, StringComparer.OrdinalIgnoreCase)
            : null;
    }

    private static IReadOnlySet<GatewayEnvironment>? ResolveAllowedEnvironments(
        IConfiguration configuration,
        SufiPaymentProviderOptions options)
    {
        var configured = configuration
            .GetSection(AllowedEnvironmentsConfigKey)
            .Get<string[]>()
            ?.Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToArray();

        if (configured is { Length: > 0 })
        {
            if (configured.Any(value => !Enum.TryParse<GatewayEnvironment>(value, ignoreCase: true, out _)))
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.UnknownProvider)
                    .WithData("Setting", AllowedEnvironmentsConfigKey);
            }

            return configured
                .Select(value => Enum.Parse<GatewayEnvironment>(value, ignoreCase: true))
                .ToHashSet();
        }

        var defaults = options.DefaultAllowedEnvironments?.ToArray();

        // Null means "no environment allow-list": every environment is allowed (Development).
        return defaults is { Length: > 0 } ? defaults.ToHashSet() : null;
    }

    private static IReadOnlyDictionary<string, ISufiPaymentProvider> CreateProviderMap(IEnumerable<ISufiPaymentProvider> providers)
    {
        var result = new Dictionary<string, ISufiPaymentProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            if (!result.TryAdd(provider.Key, provider))
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.DuplicateProvider)
                    .WithData("ProviderKey", provider.Key);
            }
        }

        return result;
    }
}
