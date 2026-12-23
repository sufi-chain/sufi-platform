using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class FundReservation : Entity<Guid>
{
    public Guid? TenantId { get; private set; }
    public Guid WalletId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal SettledAmount { get; private set; }
    public decimal RemainingAmount => Amount - SettledAmount;
    public FundReservationStatus Status { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public string? SourceId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? TerminalAt { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected FundReservation()
    {
    }

    internal FundReservation(
        Guid id,
        Guid? tenantId,
        Guid walletId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime createdAt,
        DateTime? expiresAt) : base(id)
    {
        TenantId = tenantId;
        WalletId = walletId;
        Amount = amount;
        SourceType = Check.NotNullOrWhiteSpace(sourceType, nameof(sourceType), SufiFinanceWalletsConsts.SourceTypeLength);
        SourceId = Check.Length(sourceId, nameof(sourceId), SufiFinanceWalletsConsts.SourceIdLength);
        IdempotencyKey = Check.NotNullOrWhiteSpace(idempotencyKey, nameof(idempotencyKey), SufiFinanceWalletsConsts.IdempotencyKeyLength);
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Status = FundReservationStatus.Active;
    }

    internal void Settle(decimal amount, DateTime terminalAt)
    {
        EnsureActive();
        SettledAmount = amount;
        Status = FundReservationStatus.Settled;
        TerminalAt = terminalAt;
    }

    internal void Release(DateTime terminalAt, string? reason, bool expired)
    {
        EnsureActive();
        Status = expired ? FundReservationStatus.Expired : FundReservationStatus.Released;
        TerminalAt = terminalAt;
        Reason = Check.Length(reason, nameof(reason), SufiFinanceWalletsConsts.ReasonLength);
    }

    private void EnsureActive()
    {
        if (Status != FundReservationStatus.Active)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidReservationState)
                .WithData("Status", Status);
        }
    }
}
