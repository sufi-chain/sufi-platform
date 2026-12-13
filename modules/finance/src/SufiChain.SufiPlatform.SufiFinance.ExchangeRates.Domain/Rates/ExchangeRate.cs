using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.ETOs;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeRate : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string FromCurrency { get; private set; } = string.Empty;
    public string ToCurrency { get; private set; } = string.Empty;
    public decimal Rate { get; private set; }
    public string ProviderKey { get; private set; } = string.Empty;
    public bool IsManual { get; private set; }
    public int Priority { get; private set; }
    public DateTime ObservedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsActive { get; private set; }
    public string? Notes { get; private set; }

    protected ExchangeRate() { }

    public ExchangeRate(Guid id, Guid? tenantId, string fromCurrency, string toCurrency, decimal rate,
        string providerKey, bool isManual, int priority, DateTime observedAt, DateTime expiresAt,
        Guid eventId, string? notes = null) : base(id)
    {
        TenantId = tenantId;
        FromCurrency = Normalize(fromCurrency);
        ToCurrency = Normalize(toCurrency);
        if (FromCurrency == ToCurrency) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.SameCurrency);
        Update(rate, providerKey, isManual, priority, observedAt, expiresAt, eventId, notes);
        IsActive = true;
    }

    public void Update(decimal rate, string providerKey, bool isManual, int priority, DateTime observedAt,
        DateTime expiresAt, Guid eventId, string? notes = null)
    {
        if (rate <= 0) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidRate);
        Rate = rate;
        ProviderKey = Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey), SufiFinanceExchangeRatesConsts.ProviderKeyLength);
        IsManual = isManual;
        Priority = priority;
        ObservedAt = observedAt;
        ExpiresAt = expiresAt;
        Notes = Check.Length(notes, nameof(notes), SufiFinanceExchangeRatesConsts.NotesLength);
        AddDistributedEvent(new ExchangeRateUpdatedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = observedAt, ExchangeRateId = Id,
            FromCurrency = FromCurrency, ToCurrency = ToCurrency, Rate = rate, ProviderKey = ProviderKey,
            ObservedAt = observedAt, ExpiresAt = expiresAt, IsManual = isManual
        });
    }

    public bool IsUsable(DateTime asOf) => IsActive && Rate > 0 && ExpiresAt > asOf;
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
    public static string Normalize(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceExchangeRatesConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
}
