namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public static class SufiFinanceWalletsErrorCodes
{
    public const string Namespace = "SufiFinance.Wallets";
    public const string InvalidAmount = Namespace + ":InvalidAmount";
    public const string InsufficientAvailableBalance = Namespace + ":InsufficientAvailableBalance";
    public const string WalletNotEmpty = Namespace + ":WalletNotEmpty";
    public const string WalletInactive = Namespace + ":WalletInactive";
    public const string InvalidReservationState = Namespace + ":InvalidReservationState";
    public const string SettlementExceedsReservation = Namespace + ":SettlementExceedsReservation";
    public const string ReservationNotExpired = Namespace + ":ReservationNotExpired";
    public const string ReservationNotFound = Namespace + ":ReservationNotFound";
    public const string EntryNotFound = Namespace + ":EntryNotFound";
    public const string EntryAlreadyReversed = Namespace + ":EntryAlreadyReversed";
    public const string EntryCannotBeReversed = Namespace + ":EntryCannotBeReversed";
    public const string IdempotencyConflict = Namespace + ":IdempotencyConflict";
    public const string AiCreditTenantRequired = Namespace + ":AiCreditTenantRequired";
    public const string AiCreditLedgerNotReadable = Namespace + ":AiCreditLedgerNotReadable";
    public const string AiCreditPlanInvalid = Namespace + ":AiCreditPlanInvalid";
    public const string AiCreditInvalidPeriod = Namespace + ":AiCreditInvalidPeriod";
}
