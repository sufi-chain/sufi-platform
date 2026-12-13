using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class CreateUpdateCurrencyDto
{
    [Required, StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceConsts.CurrencyNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceConsts.CurrencySymbolLength)]
    public string Symbol { get; set; } = string.Empty;

    [Range(0, SufiFinanceConsts.MaxCurrencyPrecision)]
    public int Precision { get; set; }

    public CurrencyRoundingMode RoundingMode { get; set; }

    [StringLength(SufiFinanceConsts.CurrencyCodeLength)]
    public string? BaseUnitCode { get; set; }

    [Range(typeof(decimal), "0.000000000000000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal BaseUnitRatio { get; set; } = 1m;
}
