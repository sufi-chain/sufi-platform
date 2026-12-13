using SufiChain.SufiPlatform.EventBus;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.ETOs;

[Serializable]
[EventName("SufiFinance.Wallet.Created")]
public class WalletCreatedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public string OwnerType { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Wallet.Credited")]
public class WalletCreditedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public string OwnerType { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal NewBalance { get; set; }
    public Guid EntryId { get; set; }
    public string SourceType { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Wallet.Debited")]
public class WalletDebitedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public string OwnerType { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal NewBalance { get; set; }
    public Guid EntryId { get; set; }
    public string SourceType { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Wallet.FundsReserved")]
public class FundsReservedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public new string? SourceId { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

[Serializable]
[EventName("SufiFinance.Wallet.BalanceLocked")]
public class WalletBalanceLockedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Wallet.BalanceUnlocked")]
public class WalletBalanceUnlockedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

[Serializable]
[EventName("SufiFinance.Wallet.FundsSettled")]
public class FundsSettledEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal SettledAmount { get; set; }
    public decimal ReleasedAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid EntryId { get; set; }
}

[Serializable]
[EventName("SufiFinance.Wallet.FundsReservationReleased")]
public class FundsReservationReleasedEto : SufiIntegrationEto
{
    public Guid WalletId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal ReleasedAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public bool IsExpired { get; set; }
    public string? Reason { get; set; }
}
