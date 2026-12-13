using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// One host-scoped AI Credit ledger per tenant.
/// Writes go through <see cref="AiCreditLedgerManager"/> so a repeated source key does not post twice.
/// Usage debit reads <see cref="AiCreditNegativeGraceReader"/> and does not hard-code the grace.
/// Callers turn this on with <c>SufiFinance.AiCredits</c>. That feature stays off until an administrator enables it.
/// </summary>
public class AiCreditLedgerAccount : DomainService, IAiCreditLedgerAccount
{
    private readonly IAiCreditLedgerRepository _ledgers;
    private readonly IAiCreditLedgerEntryRepository _entries;
    private readonly AiCreditLedgerManager _manager;
    private readonly AiCreditNegativeGraceReader _grace;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly ICurrentTenant _currentTenant;

    public AiCreditLedgerAccount(
        IAiCreditLedgerRepository ledgers,
        IAiCreditLedgerEntryRepository entries,
        AiCreditLedgerManager manager,
        AiCreditNegativeGraceReader grace,
        IGuidGenerator guids,
        IClock clock,
        ICurrentTenant currentTenant)
    {
        _ledgers = ledgers;
        _entries = entries;
        _manager = manager;
        _grace = grace;
        _guids = guids;
        _clock = clock;
        _currentTenant = currentTenant;
    }

    public virtual async Task<AiCreditLedger> EnsureAsync(
        Guid subjectTenantId,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant(subjectTenantId);
        using (_currentTenant.Change(null))
        {
            var existing = await _ledgers.FindBySubjectTenantAsync(subjectTenantId, cancellationToken);
            if (existing != null)
            {
                return existing;
            }

            var ledger = new AiCreditLedger(_guids.Create(), subjectTenantId);
            await _ledgers.InsertAsync(ledger, autoSave: true, cancellationToken: cancellationToken);
            return ledger;
        }
    }

    public virtual async Task<AiCreditBalance> GetBalanceAsync(
        Guid subjectTenantId,
        Guid? callerTenantId,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant(subjectTenantId);
        using (_currentTenant.Change(null))
        {
            var ledger = await _ledgers.FindBySubjectTenantAsync(subjectTenantId, cancellationToken);
            if (ledger == null)
            {
                if (callerTenantId.HasValue && callerTenantId.Value != subjectTenantId)
                {
                    throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditLedgerNotReadable);
                }

                return new AiCreditBalance(0m, 0m);
            }

            return ledger.ReadBalance(callerTenantId);
        }
    }

    public virtual async Task<bool> HasEntryAsync(
        Guid subjectTenantId,
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        EnsureTenant(subjectTenantId);
        using (_currentTenant.Change(null))
        {
            var ledger = await _ledgers.FindBySubjectTenantAsync(subjectTenantId, cancellationToken);
            if (ledger == null)
            {
                return false;
            }

            var entry = await _entries.FindBySourceKeyAsync(ledger.Id, sourceKey, cancellationToken);
            return entry != null;
        }
    }

    public virtual async Task<AiCreditLedgerEntry> GrantIncludedAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        Guid? planId = null,
        DateTime? periodStart = null,
        DateTime? periodEnd = null,
        CancellationToken cancellationToken = default)
    {
        var ledger = await EnsureAsync(subjectTenantId, cancellationToken);
        return await _manager.GrantIncludedAsync(
            ledger.Id,
            amount,
            sourceKey,
            _clock.Now,
            planId,
            periodStart,
            periodEnd);
    }

    public virtual async Task<AiCreditLedgerEntry> TopUpPurchasedAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        var ledger = await EnsureAsync(subjectTenantId, cancellationToken);
        return await _manager.TopUpPurchasedAsync(ledger.Id, amount, sourceKey, _clock.Now);
    }

    public virtual async Task<AiCreditLedgerEntry> DebitUsageAsync(
        Guid subjectTenantId,
        decimal amount,
        string sourceKey,
        CancellationToken cancellationToken = default)
    {
        var ledger = await EnsureAsync(subjectTenantId, cancellationToken);
        var graceLimit = await _grace.GetAsync();
        return await _manager.DebitUsageAsync(ledger.Id, amount, sourceKey, _clock.Now, graceLimit);
    }

    public virtual async Task<AiCreditLedgerEntry> ExpireIncludedAsync(
        Guid subjectTenantId,
        string sourceKey,
        DateTime? periodStart = null,
        DateTime? periodEnd = null,
        CancellationToken cancellationToken = default)
    {
        var ledger = await EnsureAsync(subjectTenantId, cancellationToken);
        return await _manager.ExpireIncludedAsync(ledger.Id, sourceKey, _clock.Now, periodStart, periodEnd);
    }

    private static void EnsureTenant(Guid subjectTenantId)
    {
        if (subjectTenantId == Guid.Empty)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.AiCreditTenantRequired);
        }
    }
}
