using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ConversionQuote : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string FromCurrency { get; private set; } = string.Empty;
    public string ToCurrency { get; private set; } = string.Empty;
    public decimal SourceAmount { get; private set; }
    public decimal Rate { get; private set; }
    public decimal ResultAmount { get; private set; }
    public int Precision { get; private set; }
    public string ProviderKey { get; private set; } = string.Empty;
    public DateTime ObservedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string Path { get; private set; } = string.Empty;

    protected ConversionQuote() { }

    public ConversionQuote(Guid id, Guid? tenantId, string fromCurrency, string toCurrency, decimal sourceAmount,
        decimal rate, int precision, string providerKey, DateTime observedAt, DateTime createdAt,
        DateTime expiresAt, string path) : base(id)
    {
        if (sourceAmount < 0) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidAmount);
        if (rate <= 0) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidRate);
        if (precision is < 0 or > 28) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidPrecision);
        TenantId = tenantId;
        FromCurrency = ExchangeRate.Normalize(fromCurrency);
        ToCurrency = ExchangeRate.Normalize(toCurrency);
        SourceAmount = sourceAmount;
        Rate = rate;
        Precision = precision;
        ResultAmount = decimal.Round(sourceAmount * rate, precision, MidpointRounding.AwayFromZero);
        ProviderKey = providerKey;
        ObservedAt = observedAt;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Path = path;
    }

    public void EnsureUsable(DateTime asOf)
    {
        if (ExpiresAt <= asOf) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.QuoteExpired);
    }
}
