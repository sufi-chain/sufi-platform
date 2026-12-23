using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class WalletEntry : Entity<Guid>
{
    public Guid? TenantId { get; private set; }
    public Guid WalletId { get; private set; }
    public WalletEntryType EntryType { get; private set; }
    public decimal Amount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public string? SourceId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid? ReservationId { get; private set; }
    public Guid? ReversalOfEntryId { get; private set; }
    public string? Description { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public Guid? ActorId { get; private set; }
    public WalletLedgerPostingStatus PostingStatus { get; private set; }

    protected WalletEntry()
    {
    }

    internal WalletEntry(
        Guid id,
        Guid? tenantId,
        Guid walletId,
        WalletEntryType entryType,
        decimal amount,
        decimal balanceAfter,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid? reservationId = null,
        Guid? reversalOfEntryId = null,
        string? description = null) : base(id)
    {
        TenantId = tenantId;
        WalletId = walletId;
        EntryType = entryType;
        Amount = amount;
        BalanceAfter = balanceAfter;
        SourceType = Check.NotNullOrWhiteSpace(sourceType, nameof(sourceType), SufiFinanceWalletsConsts.SourceTypeLength);
        SourceId = Check.Length(sourceId, nameof(sourceId), SufiFinanceWalletsConsts.SourceIdLength);
        IdempotencyKey = Check.NotNullOrWhiteSpace(idempotencyKey, nameof(idempotencyKey), SufiFinanceWalletsConsts.IdempotencyKeyLength);
        ReservationId = reservationId;
        ReversalOfEntryId = reversalOfEntryId;
        Description = Check.Length(description, nameof(description), SufiFinanceWalletsConsts.DescriptionLength);
        OccurredAt = occurredAt;
        ActorId = actorId;
        PostingStatus = WalletLedgerPostingStatus.NotRequired;
    }

    internal bool MarkPostingPending()
    {
        if (PostingStatus == WalletLedgerPostingStatus.PostingPending)
        {
            return false;
        }

        PostingStatus = WalletLedgerPostingStatus.PostingPending;
        return true;
    }
}
