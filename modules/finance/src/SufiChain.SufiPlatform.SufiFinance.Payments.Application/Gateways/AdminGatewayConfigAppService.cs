using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using System.Linq.Dynamic.Core;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Authorize(SufiFinancePaymentsPermissions.ManageGateways)]
public class AdminGatewayConfigAppService : SufiApplicationService, IAdminGatewayConfigAppService
{
    private readonly IGatewayConfigRepository _gatewayRepository;
    private readonly ISufiPaymentProviderRegistry _providerRegistry;
    private readonly IGatewayParameterProtector _parameterProtector;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IConfiguration _configuration;
    private readonly IPaymentPublicBaseUrlResolver _publicBaseUrlResolver;
    private readonly ITenantDomainStore _tenantDomainStore;
    private readonly ZarinPalRecoverySettingsReader _recoverySettings;

    public AdminGatewayConfigAppService(
        IGatewayConfigRepository gatewayRepository,
        ISufiPaymentProviderRegistry providerRegistry,
        IGatewayParameterProtector parameterProtector,
        IGuidGenerator guidGenerator,
        IConfiguration configuration,
        IPaymentPublicBaseUrlResolver publicBaseUrlResolver,
        ITenantDomainStore tenantDomainStore,
        ZarinPalRecoverySettingsReader recoverySettings)
    {
        _gatewayRepository = gatewayRepository;
        _providerRegistry = providerRegistry;
        _parameterProtector = parameterProtector;
        _guidGenerator = guidGenerator;
        _configuration = configuration;
        _publicBaseUrlResolver = publicBaseUrlResolver;
        _tenantDomainStore = tenantDomainStore;
        _recoverySettings = recoverySettings;
        LocalizationResource = typeof(SufiFinanceResource);
    }

    public virtual Task<List<ProviderDescriptorDto>> GetProvidersAsync()
    {
        return Task.FromResult(_providerRegistry.GetDescriptors()
            .OrderBy(descriptor => descriptor.DisplayName)
            .Select(GatewayMapping.Map)
            .ToList());
    }

    public virtual async Task<PaymentCallbackOriginDto> GetCallbackOriginAsync(string? providerKey = null)
    {
        var origin = await _publicBaseUrlResolver.ResolveAsync(CurrentTenant.Id);
        var sampleProvider = providerKey.IsNullOrWhiteSpace()
            ? (_providerRegistry.GetDescriptors().OrderBy(descriptor => descriptor.DisplayName).FirstOrDefault()?.Key
               ?? "Shaparak.ZarinPal")
            : providerKey!;
        var usesVerifiedDomain = CurrentTenant.Id == null
            || !string.IsNullOrWhiteSpace(await _tenantDomainStore.FindPrimaryHostAsync(CurrentTenant.Id.Value));

        return new PaymentCallbackOriginDto
        {
            Origin = origin,
            SampleCallbackUrl = PaymentCallbackUrls.Build(origin, sampleProvider, "…"),
            UsesVerifiedDomain = usesVerifiedDomain
        };
    }

    public virtual async Task<PagedResultDto<GatewayConfigDto>> GetListAsync(GetGatewayConfigsInput input)
    {
        var query = await _gatewayRepository.GetQueryableAsync();
        query = query
            .WhereIf(!input.Filter.IsNullOrWhiteSpace(), gateway => gateway.Name.Contains(input.Filter!))
            .WhereIf(!input.ProviderKey.IsNullOrWhiteSpace(), gateway => gateway.ProviderKey == input.ProviderKey);

        var totalCount = await AsyncExecuter.CountAsync(query);
        var sorting = input.Sorting.IsNullOrWhiteSpace() ? nameof(GatewayConfig.SortOrder) : input.Sorting!;
        var gateways = await AsyncExecuter.ToListAsync(
            query.OrderBy(sorting).PageBy(input.SkipCount, input.MaxResultCount));
        return new PagedResultDto<GatewayConfigDto>(
            totalCount,
            gateways.Select(gateway => Map(gateway)).ToList());
    }

    public virtual async Task<GatewayConfigDto> GetAsync(Guid id)
    {
        return Map(await _gatewayRepository.GetAsync(id));
    }

    public virtual async Task<GatewayConfigDto> CreateAsync(SaveGatewayConfigDto input)
    {
        var descriptor = ValidateInput(input, existing: null);
        await EnsureTimeoutAsync(descriptor, input.TimeoutMinutes);
        var gateway = new GatewayConfig(
            _guidGenerator.Create(),
            CurrentTenant.Id,
            input.Name,
            descriptor.Key,
            input.SupportedCurrencyCodes,
            input.Environment,
            input.TimeoutMinutes,
            input.SortOrder,
            input.IsActive);
        if (input.IsActive)
        {
            PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);
            PaymentCallbackUrls.EnsureHttpsBase(_configuration);
        }

        gateway.ReplaceEncryptedParameters(_parameterProtector.Protect(BuildParameters(input, descriptor, existingPlaintext: null, existingCiphertext: null)));
        await _gatewayRepository.InsertAsync(gateway, autoSave: true);
        return Map(gateway);
    }

    public virtual async Task<GatewayConfigDto> UpdateAsync(Guid id, SaveGatewayConfigDto input)
    {
        var gateway = await _gatewayRepository.GetAsync(id);
        var descriptor = ValidateInput(input, gateway);
        await EnsureTimeoutAsync(descriptor, input.TimeoutMinutes);
        gateway.SetDetails(
            input.Name,
            input.SupportedCurrencyCodes,
            input.Environment,
            input.TimeoutMinutes,
            input.SortOrder);
        if (input.IsActive)
        {
            PaymentCallbackUrls.EnsureHttpsBase(_configuration);
            PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);
            gateway.Activate();
        }
        else
        {
            gateway.Deactivate();
        }

        var existingCiphertext = gateway.Parameters.ToDictionary(
            parameter => parameter.Key,
            parameter => parameter.Value,
            StringComparer.OrdinalIgnoreCase);
        var existingPlaintext = _parameterProtector.Unprotect(existingCiphertext);
        gateway.ReplaceEncryptedParameters(_parameterProtector.Protect(
            BuildParameters(input, descriptor, existingPlaintext, existingCiphertext)));
        await _gatewayRepository.UpdateAsync(gateway, autoSave: true);
        return Map(gateway);
    }

    public virtual async Task<GatewayConfigDto> TestAsync(Guid id)
    {
        var gateway = await _gatewayRepository.GetAsync(id);
        var descriptor = _providerRegistry.GetDescriptor(gateway.ProviderKey);
        PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);
        ValidateParameters(descriptor, _parameterProtector.Unprotect(gateway.Parameters));
        _providerRegistry.GetProvider(gateway.ProviderKey);
        gateway.SetHealth(true, Clock.Now, _guidGenerator.Create());
        await _gatewayRepository.UpdateAsync(gateway, autoSave: true);
        return Map(gateway);
    }

    public virtual async Task SetActiveAsync(Guid id, bool isActive)
    {
        var gateway = await _gatewayRepository.GetAsync(id);
        if (isActive)
        {
            PaymentCallbackUrls.EnsureHttpsBase(_configuration);
            PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, _providerRegistry.GetDescriptor(gateway.ProviderKey), gateway);
            gateway.Activate();
        }
        else
        {
            gateway.Deactivate();
        }

        await _gatewayRepository.UpdateAsync(gateway, autoSave: true);
    }

    private ProviderDescriptor ValidateInput(SaveGatewayConfigDto input, GatewayConfig? existing)
    {
        var descriptor = _providerRegistry.GetDescriptor(input.ProviderKey);
        if (existing != null && !string.Equals(existing.ProviderKey, descriptor.Key, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ProviderKeyMismatch);
        }

        if (descriptor.IsSandboxOnly && input.Environment == GatewayEnvironment.Production)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed)
                .WithData("ProviderKey", descriptor.Key)
                .WithData("Environment", input.Environment);
        }

        if (input.SupportedCurrencyCodes.Count == 0)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnsupportedCurrency)
                .WithData("ProviderKey", descriptor.Key);
        }

        var invalidCurrency = input.SupportedCurrencyCodes.FirstOrDefault(currency =>
            !descriptor.SupportedCurrencyCodes.Contains(currency, StringComparer.OrdinalIgnoreCase));
        if (invalidCurrency != null)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnsupportedCurrency)
                .WithData("CurrencyCode", invalidCurrency);
        }

        return descriptor;
    }

    private async Task EnsureTimeoutAsync(ProviderDescriptor descriptor, int timeoutMinutes)
    {
        var options = await _recoverySettings.GetAsync();
        if (!options.Enabled)
        {
            return;
        }

        var provider = _providerRegistry.GetProvider(descriptor.Key);
        if (provider is not IZarinPalRecoveryGateway || timeoutMinutes >= options.MinimumTimeoutMinutes)
        {
            return;
        }

        throw new BusinessException(SufiFinancePaymentsErrorCodes.GatewayTimeoutTooShort)
            .WithData("TimeoutMinutes", timeoutMinutes)
            .WithData("MinimumTimeoutMinutes", options.MinimumTimeoutMinutes);
    }

    private GatewayConfigDto Map(GatewayConfig gateway)
    {
        return GatewayMapping.Map(
            gateway,
            _providerRegistry,
            _parameterProtector.Unprotect(gateway.Parameters));
    }

    private static IReadOnlyDictionary<string, string> BuildParameters(
        SaveGatewayConfigDto input,
        ProviderDescriptor descriptor,
        IReadOnlyDictionary<string, string>? existingPlaintext,
        IReadOnlyDictionary<string, string>? existingCiphertext)
    {
        var result = GatewayParameterEditor.Merge(
            descriptor,
            input.Parameters,
            existingPlaintext,
            existingCiphertext,
            input.ClearedParameterNames);
        ValidateParameters(descriptor, result);
        return result;
    }

    private static void ValidateParameters(
        ProviderDescriptor descriptor,
        IReadOnlyDictionary<string, string> parameters)
    {
        var missing = descriptor.Parameters.FirstOrDefault(parameter =>
            parameter.IsRequired
            && (!parameters.TryGetValue(parameter.Name, out var value) || value.IsNullOrWhiteSpace()));
        if (missing != null)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.GatewayParameterRequired)
                .WithData("ParameterName", missing.DisplayName);
        }
    }
}
