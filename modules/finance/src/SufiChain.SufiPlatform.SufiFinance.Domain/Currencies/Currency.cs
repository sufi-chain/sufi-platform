using SufiChain.SufiPlatform.SufiFinance.ETOs;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class Currency : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Symbol { get; private set; } = string.Empty;
    public int Precision { get; private set; }
    public CurrencyRoundingMode RoundingMode { get; private set; }
    public bool IsActive { get; private set; }
    public string? BaseUnitCode { get; private set; }
    public decimal BaseUnitRatio { get; private set; }

    protected Currency()
    {
    }

    public Currency(Guid id, Guid? tenantId, string code, string name, string symbol, int precision,
        CurrencyRoundingMode roundingMode = CurrencyRoundingMode.ToEven, bool isActive = true,
        string? baseUnitCode = null, decimal baseUnitRatio = 1m) : base(id)
    {
        TenantId = tenantId;
        Code = NormalizeCode(Check.NotNullOrWhiteSpace(code, nameof(code), SufiFinanceConsts.CurrencyCodeLength));
        SetDetails(name, symbol, precision, roundingMode);
        SetUnitRelationship(baseUnitCode, baseUnitRatio);
        IsActive = isActive;
    }

    public void SetDetails(string name, string symbol, int precision, CurrencyRoundingMode roundingMode)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), SufiFinanceConsts.CurrencyNameLength);
        Symbol = Check.NotNullOrWhiteSpace(symbol, nameof(symbol), SufiFinanceConsts.CurrencySymbolLength);
        Precision = Check.Range(precision, nameof(precision), 0, SufiFinanceConsts.MaxCurrencyPrecision);
        RoundingMode = roundingMode;
    }

    public void SetUnitRelationship(string? baseUnitCode, decimal baseUnitRatio)
    {
        if (baseUnitCode.IsNullOrWhiteSpace())
        {
            BaseUnitCode = null;
            BaseUnitRatio = 1m;
            return;
        }

        var normalizedCode = NormalizeCode(baseUnitCode!);
        if (normalizedCode == Code)
        {
            throw new BusinessException(SufiFinanceErrorCodes.CurrencyCannotReferenceItself);
        }

        if (baseUnitRatio <= 0)
        {
            throw new BusinessException(SufiFinanceErrorCodes.InvalidCurrencyUnitRelationship);
        }

        BaseUnitCode = normalizedCode;
        BaseUnitRatio = baseUnitRatio;
    }

    public void Activate(Guid eventId, DateTime occurredAt)
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        AddDistributedEvent(new CurrencyActivatedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            CurrencyId = Id,
            Code = Code
        });
    }

    public void Deactivate(Guid eventId, DateTime occurredAt)
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        AddDistributedEvent(new CurrencyDeactivatedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            CurrencyId = Id,
            Code = Code
        });
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
