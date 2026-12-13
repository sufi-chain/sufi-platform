namespace SufiChain.SufiPlatform.SufiFinance.Payments;

internal static class GatewayMapping
{
    public const string MaskedSecret = SufiFinancePaymentsConsts.MaskedGatewaySecret;

    public static GatewayConfigDto Map(
        GatewayConfig gateway,
        ISufiPaymentProviderRegistry providerRegistry,
        IReadOnlyDictionary<string, string>? plaintextParameters = null)
    {
        // A provider removed from the allow-list still has history, so this lookup
        // must not throw: admins keep seeing and deactivating the stored gateway.
        var descriptor = providerRegistry.TryGetDescriptor(gateway.ProviderKey);
        var secretNames = descriptor?.Parameters
            .Where(parameter => parameter.IsSecret)
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new GatewayConfigDto
        {
            Id = gateway.Id,
            Name = gateway.Name,
            ProviderKey = gateway.ProviderKey,
            IsActive = gateway.IsActive,
            SortOrder = gateway.SortOrder,
            TimeoutMinutes = gateway.TimeoutMinutes,
            Environment = gateway.Environment,
            IsHealthy = gateway.IsHealthy,
            LastHealthCheckAt = gateway.LastHealthCheckAt,
            SupportedCurrencyCodes = gateway.SupportedCurrencyCodes.ToList(),
            Parameters = plaintextParameters == null
                ? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                : plaintextParameters.ToDictionary(
                    parameter => parameter.Key,
                    parameter => (string?)(secretNames.Contains(parameter.Key) ? MaskedSecret : parameter.Value),
                    StringComparer.OrdinalIgnoreCase)
        };
    }

    public static ProviderDescriptorDto Map(ProviderDescriptor descriptor)
    {
        return new ProviderDescriptorDto
        {
            Key = descriptor.Key,
            DisplayName = descriptor.DisplayName,
            Icon = descriptor.Icon,
            SupportsRefund = descriptor.SupportsRefund,
            IsSandboxOnly = descriptor.IsSandboxOnly,
            SupportedCurrencyCodes = descriptor.SupportedCurrencyCodes.ToList(),
            Parameters = descriptor.Parameters.Select(parameter => new ProviderParameterDescriptorDto
            {
                Name = parameter.Name,
                DisplayName = parameter.DisplayName,
                Type = parameter.Type,
                IsRequired = parameter.IsRequired,
                IsSecret = parameter.IsSecret
            }).ToList()
        };
    }
}
