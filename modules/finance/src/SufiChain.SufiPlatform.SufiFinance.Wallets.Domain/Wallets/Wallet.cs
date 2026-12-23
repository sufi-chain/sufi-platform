using SufiChain.SufiPlatform.SufiFinance.Wallets.ETOs;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class Wallet : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<WalletEntry> _entries = [];
    private readonly List<FundReservation> _reservations = [];

    public Guid? TenantId { get; private set; }
    public string OwnerType { get; private set; } = string.Empty;
    public string OwnerId { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public decimal ReservedAmount { get; private set; }
    public decimal AvailableBalance => Balance - ReservedAmount;
    public WalletStatus Status { get; private set; }
    public IReadOnlyCollection<WalletEntry> Entries => _entries.AsReadOnly();
    public IReadOnlyCollection<FundReservation> Reservations => _reservations.AsReadOnly();

    protected Wallet()
    {
    }

    public Wallet(
        Guid id,
        Guid? tenantId,
        string ownerType,
        string ownerId,
        string currencyCode,
        Guid eventId,
        DateTime occurredAt) : base(id)
    {
        TenantId = tenantId;
        OwnerType = Check.NotNullOrWhiteSpace(ownerType, nameof(ownerType), SufiFinanceWalletsConsts.OwnerTypeLength);
        OwnerId = Check.NotNullOrWhiteSpace(ownerId, nameof(ownerId), SufiFinanceWalletsConsts.OwnerIdLength);
        CurrencyCode = NormalizeCurrency(currencyCode);
        Status = WalletStatus.Active;
        AddDistributedEvent(new WalletCreatedEto
        {
            Id = eventId,
            TenantId = tenantId,
            OccurredAt = occurredAt,
            WalletId = id,
            OwnerType = OwnerType,
            OwnerId = OwnerId,
            CurrencyCode = CurrencyCode
        });
    }

    public WalletEntry Credit(
        Guid entryId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid eventId,
        string? description = null,
        Guid? reversalOfEntryId = null)
    {
        EnsureActive();
        ValidatePositive(amount);
        var existing = FindEntry(idempotencyKey);
        if (existing != null)
        {
            EnsureEntryMatches(existing, WalletEntryType.Credit, amount, sourceType, sourceId);
            return existing;
        }
        EnsureReservationKeyNotUsed(idempotencyKey);

        Balance += amount;
        var entry = new WalletEntry(entryId, TenantId, Id, reversalOfEntryId.HasValue ? WalletEntryType.ReversalCredit : WalletEntryType.Credit,
            amount, Balance, sourceType, sourceId, idempotencyKey, occurredAt, actorId, reversalOfEntryId: reversalOfEntryId, description: description);
        _entries.Add(entry);
        AddDistributedEvent(new WalletCreditedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, WalletId = Id,
            OwnerType = OwnerType, OwnerId = OwnerId, CurrencyCode = CurrencyCode,
            Amount = amount, NewBalance = Balance, EntryId = entry.Id, SourceType = sourceType, SourceId = sourceId
        });
        return entry;
    }

    public WalletEntry Debit(
        Guid entryId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid eventId,
        string? description = null,
        Guid? reservationId = null,
        Guid? reversalOfEntryId = null)
    {
        return DebitCore(
            entryId,
            amount,
            sourceType,
            sourceId,
            idempotencyKey,
            occurredAt,
            actorId,
            eventId,
            description,
            reservationId,
            reversalOfEntryId,
            allowOverdraft: false);
    }

    /// <summary>
    /// Usage debit that may take the wallet balance negative (AI Credit grace).
    /// Idempotency and event publishing match <see cref="Debit"/>.
    /// </summary>
    public WalletEntry DebitAllowingOverdraft(
        Guid entryId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid eventId,
        string? description = null)
    {
        return DebitCore(
            entryId,
            amount,
            sourceType,
            sourceId,
            idempotencyKey,
            occurredAt,
            actorId,
            eventId,
            description,
            reservationId: null,
            reversalOfEntryId: null,
            allowOverdraft: true);
    }

    private WalletEntry DebitCore(
        Guid entryId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid eventId,
        string? description,
        Guid? reservationId,
        Guid? reversalOfEntryId,
        bool allowOverdraft)
    {
        EnsureActive();
        ValidatePositive(amount);
        var existing = FindEntry(idempotencyKey);
        if (existing != null)
        {
            EnsureEntryMatches(existing, reservationId.HasValue ? WalletEntryType.ReservationSettlement : WalletEntryType.Debit,
                amount, sourceType, sourceId);
            return existing;
        }
        EnsureReservationKeyNotUsed(idempotencyKey);

        if (!allowOverdraft)
        {
            var spendable = reservationId.HasValue ? Balance : AvailableBalance;
            if (spendable < amount)
            {
                throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
            }
        }

        Balance -= amount;
        var entryType = reversalOfEntryId.HasValue
            ? WalletEntryType.ReversalDebit
            : reservationId.HasValue ? WalletEntryType.ReservationSettlement : WalletEntryType.Debit;
        var entry = new WalletEntry(entryId, TenantId, Id, entryType, amount, Balance, sourceType, sourceId, idempotencyKey,
            occurredAt, actorId, reservationId, reversalOfEntryId, description);
        _entries.Add(entry);
        AddDistributedEvent(new WalletDebitedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, WalletId = Id,
            OwnerType = OwnerType, OwnerId = OwnerId, CurrencyCode = CurrencyCode,
            Amount = amount, NewBalance = Balance, EntryId = entry.Id, SourceType = sourceType, SourceId = sourceId
        });
        return entry;
    }

    public FundReservation Reserve(
        Guid reservationId,
        decimal amount,
        string sourceType,
        string? sourceId,
        string idempotencyKey,
        DateTime occurredAt,
        DateTime? expiresAt,
        Guid eventId)
    {
        EnsureActive();
        ValidatePositive(amount);
        var existing = FindReservation(idempotencyKey);
        if (existing != null)
        {
            if (existing.Amount != amount || existing.SourceType != sourceType || existing.SourceId != sourceId)
            {
                ThrowIdempotencyConflict();
            }
            return existing;
        }
        EnsureEntryKeyNotUsed(idempotencyKey);
        if (AvailableBalance < amount)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        }

        var reservation = new FundReservation(reservationId, TenantId, Id, amount, sourceType, sourceId, idempotencyKey, occurredAt, expiresAt);
        _reservations.Add(reservation);
        ReservedAmount += amount;
        AddDistributedEvent(new FundsReservedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, WalletId = Id,
            ReservationId = reservation.Id, Amount = amount, CurrencyCode = CurrencyCode,
            SourceType = sourceType, SourceId = sourceId, ExpiresAt = expiresAt
        });
        return reservation;
    }

    public WalletEntry SettleReservation(
        Guid reservationId,
        Guid entryId,
        decimal settledAmount,
        string idempotencyKey,
        DateTime occurredAt,
        Guid? actorId,
        Guid settledEventId,
        Guid debitEventId,
        string? description = null)
    {
        var reservation = GetReservation(reservationId);
        var existing = FindEntry(idempotencyKey);
        if (existing != null)
        {
            EnsureEntryMatches(existing, WalletEntryType.ReservationSettlement, settledAmount, reservation.SourceType, reservation.SourceId);
            return existing;
        }
        if (reservation.Status != FundReservationStatus.Active)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidReservationState);
        }
        ValidatePositive(settledAmount);
        if (settledAmount > reservation.Amount)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.SettlementExceedsReservation);
        }

        ReservedAmount -= reservation.Amount;
        var entry = Debit(entryId, settledAmount, reservation.SourceType, reservation.SourceId, idempotencyKey,
            occurredAt, actorId, debitEventId, description, reservationId);
        reservation.Settle(settledAmount, occurredAt);
        AddDistributedEvent(new FundsSettledEto
        {
            Id = settledEventId, TenantId = TenantId, OccurredAt = occurredAt, WalletId = Id,
            ReservationId = reservationId, SettledAmount = settledAmount,
            ReleasedAmount = reservation.Amount - settledAmount, CurrencyCode = CurrencyCode, EntryId = entry.Id
        });
        return entry;
    }

    public FundReservation ReleaseReservation(Guid reservationId, DateTime occurredAt, Guid eventId, string? reason = null, bool expired = false)
    {
        var reservation = GetReservation(reservationId);
        if (reservation.Status is FundReservationStatus.Released or FundReservationStatus.Expired)
        {
            return reservation;
        }
        if (reservation.Status != FundReservationStatus.Active)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidReservationState);
        }
        if (expired && (!reservation.ExpiresAt.HasValue || reservation.ExpiresAt > occurredAt))
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.ReservationNotExpired);
        }

        ReservedAmount -= reservation.Amount;
        reservation.Release(occurredAt, reason, expired);
        AddDistributedEvent(new FundsReservationReleasedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, WalletId = Id,
            ReservationId = reservationId, ReleasedAmount = reservation.Amount,
            CurrencyCode = CurrencyCode, IsExpired = expired, Reason = reason
        });
        return reservation;
    }

    public WalletEntry Reverse(Guid originalEntryId, Guid newEntryId, string idempotencyKey, string reason,
        DateTime occurredAt, Guid? actorId, Guid eventId)
    {
        var original = _entries.FirstOrDefault(entry => entry.Id == originalEntryId)
            ?? throw new BusinessException(SufiFinanceWalletsErrorCodes.EntryNotFound);
        var existing = FindEntry(idempotencyKey);
        if (existing != null)
        {
            if (existing.ReversalOfEntryId != originalEntryId)
            {
                ThrowIdempotencyConflict();
            }
            return existing;
        }
        if (_entries.Any(entry => entry.ReversalOfEntryId == originalEntryId))
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.EntryAlreadyReversed);
        }

        return original.EntryType is WalletEntryType.Credit or WalletEntryType.ReversalCredit
            ? Debit(newEntryId, original.Amount, "Reversal", original.Id.ToString(), idempotencyKey, occurredAt, actorId,
                eventId, reason, reversalOfEntryId: original.Id)
            : Credit(newEntryId, original.Amount, "Reversal", original.Id.ToString(), idempotencyKey, occurredAt, actorId,
                eventId, reason, original.Id);
    }

    public void LockAmount(decimal amount, string reason, Guid eventId, DateTime occurredAt)
    {
        EnsureActive();
        ValidatePositive(amount);
        if (AvailableBalance < amount)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        }

        ReservedAmount += amount;
        AddDistributedEvent(new WalletBalanceLockedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            WalletId = Id,
            Amount = amount,
            Reason = Check.NotNullOrWhiteSpace(reason, nameof(reason), SufiFinanceWalletsConsts.ReasonLength)
        });
    }

    public void UnlockAmount(decimal amount, string reason, Guid eventId, DateTime occurredAt)
    {
        EnsureActive();
        ValidatePositive(amount);
        if (amount > ReservedAmount)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InsufficientAvailableBalance);
        }

        ReservedAmount -= amount;
        AddDistributedEvent(new WalletBalanceUnlockedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            WalletId = Id,
            Amount = amount,
            Reason = Check.NotNullOrWhiteSpace(reason, nameof(reason), SufiFinanceWalletsConsts.ReasonLength)
        });
    }

    public void Suspend() => Status = WalletStatus.Suspended;
    public void Activate() => Status = WalletStatus.Active;
    public void Close()
    {
        if (Balance != 0 || ReservedAmount != 0) throw new BusinessException(SufiFinanceWalletsErrorCodes.WalletNotEmpty);
        Status = WalletStatus.Closed;
    }

    public bool TryMarkEntryPostingPending(string idempotencyKey)
    {
        var entry = FindEntry(idempotencyKey);
        if (entry == null)
        {
            return false;
        }

        return entry.MarkPostingPending();
    }

    private WalletEntry? FindEntry(string key) => _entries.FirstOrDefault(entry => entry.IdempotencyKey == key);
    private FundReservation? FindReservation(string key) => _reservations.FirstOrDefault(item => item.IdempotencyKey == key);
    private void EnsureEntryKeyNotUsed(string key)
    {
        if (FindEntry(key) != null) ThrowIdempotencyConflict();
    }
    private void EnsureReservationKeyNotUsed(string key)
    {
        if (FindReservation(key) != null) ThrowIdempotencyConflict();
    }
    private FundReservation GetReservation(Guid id) => _reservations.FirstOrDefault(item => item.Id == id)
        ?? throw new BusinessException(SufiFinanceWalletsErrorCodes.ReservationNotFound);
    private void EnsureActive()
    {
        if (Status != WalletStatus.Active) throw new BusinessException(SufiFinanceWalletsErrorCodes.WalletInactive);
    }
    private static void ValidatePositive(decimal amount)
    {
        if (amount <= 0) throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidAmount);
    }
    private static string NormalizeCurrency(string value) =>
        Check.NotNullOrWhiteSpace(value, nameof(value), SufiFinanceWalletsConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
    private static void EnsureEntryMatches(WalletEntry entry, WalletEntryType type, decimal amount, string sourceType, string? sourceId)
    {
        var compatibleType = entry.EntryType == type
            || (type == WalletEntryType.Credit && entry.EntryType == WalletEntryType.ReversalCredit)
            || (type == WalletEntryType.Debit && entry.EntryType == WalletEntryType.ReversalDebit);
        if (!compatibleType || entry.Amount != amount || entry.SourceType != sourceType || entry.SourceId != sourceId)
        {
            ThrowIdempotencyConflict();
        }
    }
    private static void ThrowIdempotencyConflict() => throw new BusinessException(SufiFinanceWalletsErrorCodes.IdempotencyConflict);
}
