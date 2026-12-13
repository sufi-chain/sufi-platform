namespace SufiChain.SufiPlatform.Editions;

/// <summary>
/// Optional plan price attached to an edition by a commercial host module.
/// Editions UI must not reference those modules directly.
/// </summary>
public class EditionPriceSummary
{
    public bool IsPriced { get; set; }

    public decimal? Amount { get; set; }

    public string? CurrencyCode { get; set; }
}
