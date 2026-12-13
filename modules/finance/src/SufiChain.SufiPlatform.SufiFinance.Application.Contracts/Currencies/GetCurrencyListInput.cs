using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class GetCurrencyListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}
