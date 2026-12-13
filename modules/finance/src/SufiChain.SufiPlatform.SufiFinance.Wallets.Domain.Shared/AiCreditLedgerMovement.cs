namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// A movement on the host-scoped AI Credit ledger.
/// Grant and expiry touch the included bucket. Top-up touches the purchased bucket.
/// A usage debit draws the included bucket first, then the purchased bucket.
/// </summary>
public enum AiCreditLedgerMovement
{
    Grant = 0,
    TopUp = 1,
    UsageDebit = 2,
    Expiry = 3
}
