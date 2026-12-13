using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class GatewayConfig : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly Dictionary<string, string> _parameters = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _supportedCurrencyCodes = [];

    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ProviderKey { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public int SortOrder { get; private set; }
    public int TimeoutMinutes { get; private set; }
    public GatewayEnvironment Environment { get; private set; }
    public bool? IsHealthy { get; private set; }
    public DateTime? LastHealthCheckAt { get; private set; }
    public IReadOnlyDictionary<string, string> Parameters => _parameters;
    public IReadOnlyCollection<string> SupportedCurrencyCodes => _supportedCurrencyCodes.AsReadOnly();

    protected GatewayConfig()
    {
    }

    public GatewayConfig(
        Guid id,
        Guid? tenantId,
        string name,
        string providerKey,
        IEnumerable<string> supportedCurrencyCodes,
        GatewayEnvironment environment,
        int timeoutMinutes = SufiFinancePaymentsConsts.DefaultTimeoutMinutes,
        int sortOrder = 0,
        bool isActive = true) : base(id)
    {
        TenantId = tenantId;
        ProviderKey = Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey), SufiFinancePaymentsConsts.ProviderKeyLength);
        SetDetails(name, supportedCurrencyCodes, environment, timeoutMinutes, sortOrder);
        IsActive = isActive;
    }

    public void SetDetails(
        string name,
        IEnumerable<string> supportedCurrencyCodes,
        GatewayEnvironment environment,
        int timeoutMinutes,
        int sortOrder)
    {
        if (timeoutMinutes <= 0)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidGatewayTimeout);
        }

        Name = Check.NotNullOrWhiteSpace(name, nameof(name), SufiFinancePaymentsConsts.GatewayNameLength);
        TimeoutMinutes = timeoutMinutes;
        SortOrder = sortOrder;
        Environment = environment;
        _supportedCurrencyCodes.Clear();
        _supportedCurrencyCodes.AddRange(supportedCurrencyCodes
            .Select(code => Check.NotNullOrWhiteSpace(code, nameof(supportedCurrencyCodes), SufiFinancePaymentsConsts.CurrencyCodeLength).Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public void ReplaceEncryptedParameters(IReadOnlyDictionary<string, string> encryptedParameters)
    {
        _parameters.Clear();
        foreach (var parameter in encryptedParameters)
        {
            _parameters.Add(
                Check.NotNullOrWhiteSpace(parameter.Key, nameof(parameter.Key), SufiFinancePaymentsConsts.ParameterNameLength),
                Check.NotNullOrWhiteSpace(parameter.Value, nameof(parameter.Value), SufiFinancePaymentsConsts.ParameterValueLength));
        }
    }

    public bool SupportsCurrency(string currencyCode)
    {
        return _supportedCurrencyCodes.Contains(currencyCode.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    public void SetHealth(bool isHealthy, DateTime checkedAt, Guid eventId)
    {
        var changed = IsHealthy != isHealthy;
        IsHealthy = isHealthy;
        LastHealthCheckAt = checkedAt;
        if (changed)
        {
            AddDistributedEvent(new GatewayHealthChangedEto
            {
                Id = eventId,
                TenantId = TenantId,
                OccurredAt = checkedAt,
                GatewayConfigId = Id,
                ProviderKey = ProviderKey,
                IsHealthy = isHealthy
            });
        }
    }
}
