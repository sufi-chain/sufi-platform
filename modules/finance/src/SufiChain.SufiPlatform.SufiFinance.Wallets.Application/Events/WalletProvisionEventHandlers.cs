using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.ETOs;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public class CurrencyActivatedWalletProvisionHandler :
    IDistributedEventHandler<CurrencyActivatedEto>, ITransientDependency
{
    private readonly IWalletRepository _wallets;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly IDistributedEventIdempotencyStore _idempotency;
    private readonly ICurrentTenant _currentTenant;

    public CurrencyActivatedWalletProvisionHandler(
        IWalletRepository wallets,
        IGuidGenerator guids,
        IClock clock,
        IAsyncQueryableExecuter asyncExecuter,
        IDistributedEventIdempotencyStore idempotency,
        ICurrentTenant currentTenant)
    {
        _wallets = wallets;
        _guids = guids;
        _clock = clock;
        _asyncExecuter = asyncExecuter;
        _idempotency = idempotency;
        _currentTenant = currentTenant;
    }

    public virtual async Task HandleEventAsync(CurrencyActivatedEto eventData)
    {
        if (eventData.Id != Guid.Empty && !await _idempotency.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            var owners = await _asyncExecuter.ToListAsync(
                (await _wallets.GetQueryableAsync())
                .Select(wallet => new { wallet.OwnerType, wallet.OwnerId })
                .Distinct());
            foreach (var owner in owners)
            {
                if (await _wallets.FindByOwnerAsync(eventData.TenantId, owner.OwnerType, owner.OwnerId, eventData.Code) != null)
                {
                    continue;
                }

                await _wallets.InsertAsync(new Wallet(
                    _guids.Create(),
                    eventData.TenantId,
                    owner.OwnerType,
                    owner.OwnerId,
                    eventData.Code,
                    _guids.Create(),
                    eventData.OccurredAt == default ? _clock.Now : eventData.OccurredAt), autoSave: true);
            }
        }
    }
}

public class UserCreatedWalletProvisionHandler :
    IDistributedEventHandler<SufiFinanceUserCreatedEto>, ITransientDependency
{
    private readonly IWalletFundsIntegrationService _funds;
    private readonly IDistributedEventIdempotencyStore _idempotency;
    private readonly ICurrentTenant _currentTenant;

    public UserCreatedWalletProvisionHandler(
        IWalletFundsIntegrationService funds,
        IDistributedEventIdempotencyStore idempotency,
        ICurrentTenant currentTenant)
    {
        _funds = funds;
        _idempotency = idempotency;
        _currentTenant = currentTenant;
    }

    public virtual async Task HandleEventAsync(SufiFinanceUserCreatedEto eventData)
    {
        if (eventData.UserId == Guid.Empty)
        {
            return;
        }

        if (eventData.Id != Guid.Empty && !await _idempotency.TryBeginAsync(eventData.Id, eventData.TenantId))
        {
            return;
        }

        using (_currentTenant.Change(eventData.TenantId))
        {
            await _funds.EnsureUserWalletAsync(eventData.UserId);
        }
    }
}
