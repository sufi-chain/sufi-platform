namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public enum WalletEntryType
{
    Credit = 0,
    Debit = 1,
    ReservationSettlement = 2,
    ReversalCredit = 3,
    ReversalDebit = 4
}

/// <summary>
/// Whether a wallet ledger entry still needs an accounting posting.
/// <see cref="NotRequired"/> is the stored default. <see cref="PostingPending"/> means the
/// credit is saved and a posting rule was not available.
/// </summary>
public enum WalletLedgerPostingStatus
{
    NotRequired = 0,
    PostingPending = 1
}
