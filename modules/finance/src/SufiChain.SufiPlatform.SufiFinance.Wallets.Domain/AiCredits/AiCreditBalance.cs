namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Included and purchased AI Credit balances for one tenant, in AIC (two decimal places).
/// </summary>
public sealed class AiCreditBalance
{
    public AiCreditBalance(decimal included, decimal purchased)
    {
        Included = included;
        Purchased = purchased;
    }

    public decimal Included { get; }

    public decimal Purchased { get; }

    public decimal Total => Included + Purchased;
}
