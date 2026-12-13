using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class CurrencyDto : EntityDto<Guid>
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int Precision { get; set; }
    public CurrencyRoundingMode RoundingMode { get; set; }
    public bool IsActive { get; set; }
    public string? BaseUnitCode { get; set; }
    public decimal BaseUnitRatio { get; set; }
}
