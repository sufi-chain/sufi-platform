using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class WalletDto : EntityDto<Guid>
{
    public string OwnerType { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    /// <summary>User name when <see cref="OwnerType"/> is User. The id stays on the details view.</summary>
    public string? OwnerDisplayName { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public decimal ReservedAmount { get; set; }
    public decimal AvailableBalance { get; set; }
    public WalletStatus Status { get; set; }
    public List<WalletEntryDto> Entries { get; set; } = [];
    public List<FundReservationDto> Reservations { get; set; } = [];
}

public class WalletEntryDto : EntityDto<Guid>
{
    public WalletEntryType EntryType { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string? SourceId { get; set; }
    public Guid? ReservationId { get; set; }
    public Guid? ReversalOfEntryId { get; set; }
    public string? Description { get; set; }
    public DateTime OccurredAt { get; set; }
    public WalletLedgerPostingStatus PostingStatus { get; set; }
}

public class FundReservationDto : EntityDto<Guid>
{
    public decimal Amount { get; set; }
    public decimal SettledAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public FundReservationStatus Status { get; set; }
    public string SourceType { get; set; } = string.Empty;
    public string? SourceId { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? TerminalAt { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class GetWalletsInput : PagedAndSortedResultRequestDto
{
    public string? OwnerType { get; set; }
    public string? Filter { get; set; }
    public string? CurrencyCode { get; set; }
    public WalletStatus? Status { get; set; }
}

public class WalletOperationDto
{
    [Required, StringLength(SufiFinanceWalletsConsts.OwnerTypeLength)]
    public string OwnerType { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceWalletsConsts.OwnerIdLength)]
    public string OwnerId { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceWalletsConsts.CurrencyCodeLength)]
    public string CurrencyCode { get; set; } = string.Empty;
    [Range(typeof(decimal), "0.00000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }
    [Required, StringLength(SufiFinanceWalletsConsts.IdempotencyKeyLength)]
    public string IdempotencyKey { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceWalletsConsts.SourceTypeLength)]
    public string SourceType { get; set; } = string.Empty;
    [StringLength(SufiFinanceWalletsConsts.SourceIdLength)]
    public string? SourceId { get; set; }
    [StringLength(SufiFinanceWalletsConsts.DescriptionLength)]
    public string? Description { get; set; }
}

public class ReserveFundsDto : WalletOperationDto
{
    public DateTime? ExpiresAt { get; set; }
}

public class SettleFundsDto
{
    public Guid WalletId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    [Required] public string IdempotencyKey { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ReleaseFundsDto
{
    public Guid WalletId { get; set; }
    public Guid ReservationId { get; set; }
    [Required] public string IdempotencyKey { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class ReverseEntryDto
{
    public Guid WalletId { get; set; }
    public Guid EntryId { get; set; }
    [Required] public string IdempotencyKey { get; set; } = string.Empty;
    [Required] public string Reason { get; set; } = string.Empty;
}

public class ManualWalletAdjustmentDto
{
    public decimal Amount { get; set; }
    [Required, StringLength(SufiFinanceWalletsConsts.ReasonLength)]
    public string Reason { get; set; } = string.Empty;
    [Required] public string IdempotencyKey { get; set; } = string.Empty;
}

public class WalletOperationResultDto
{
    public Guid WalletId { get; set; }
    public Guid? EntryId { get; set; }
    public Guid? ReservationId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Balance { get; set; }
    public decimal ReservedAmount { get; set; }
    public decimal AvailableBalance { get; set; }
    public FundReservationStatus? ReservationStatus { get; set; }
}
