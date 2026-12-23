using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

[Authorize(SufiFinanceWalletsPermissions.Default)]
public class WalletAppService : SufiApplicationService, IWalletAppService
{
    private readonly IWalletRepository _repository;

    public WalletAppService(IWalletRepository repository) => _repository = repository;

    public virtual async Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input)
    {
        var ownerId = CurrentUser.Id?.ToString();
        if (!ownerId.IsNullOrWhiteSpace())
        {
            var defaultCurrency = input.CurrencyCode.IsNullOrWhiteSpace() ? "IRR" : input.CurrencyCode!.Trim().ToUpperInvariant();
            if (await _repository.FindByOwnerAsync(CurrentTenant.Id, "User", ownerId!, defaultCurrency) == null)
            {
                await _repository.InsertAsync(new Wallet(GuidGenerator.Create(), CurrentTenant.Id, "User", ownerId!,
                    defaultCurrency, GuidGenerator.Create(), Clock.Now), autoSave: true);
            }
        }
        var items = await _repository.GetListAsync("User", ownerId, input.CurrencyCode, input.Status,
            input.SkipCount, input.MaxResultCount, input.Sorting);
        return new PagedResultDto<WalletDto>(
            await _repository.GetCountAsync("User", ownerId, input.CurrencyCode, input.Status),
            items.Select(WalletMapping.Map).ToList());
    }

    public virtual async Task<WalletDto> GetAsync(Guid id)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        if (wallet.OwnerType != "User" || wallet.OwnerId != CurrentUser.Id?.ToString())
        {
            throw new EntityNotFoundException(typeof(Wallet), id);
        }
        return WalletMapping.Map(wallet);
    }
}

[Authorize(SufiFinanceWalletsPermissions.Admin)]
public class AdminWalletAppService : SufiApplicationService, IAdminWalletAppService
{
    private readonly IWalletRepository _repository;
    private readonly IGuidGenerator _guidGenerator;

    public AdminWalletAppService(IWalletRepository repository, IGuidGenerator guidGenerator)
    {
        _repository = repository;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input)
    {
        var items = (await _repository.GetListAsync(input.OwnerType, input.Filter, input.CurrencyCode, input.Status,
            input.SkipCount, input.MaxResultCount, input.Sorting)).Select(WalletMapping.Map).ToList();
        await ApplyOwnerNamesAsync(items);
        return new PagedResultDto<WalletDto>(
            await _repository.GetCountAsync(input.OwnerType, input.Filter, input.CurrencyCode, input.Status),
            items);
    }

    public virtual async Task<WalletDto> GetAsync(Guid id)
    {
        var dto = WalletMapping.Map(await _repository.GetAsync(id, includeDetails: true));
        await ApplyOwnerNamesAsync([dto]);
        return dto;
    }

    private async Task ApplyOwnerNamesAsync(List<WalletDto> items)
    {
        var users = LazyServiceProvider.LazyGetService<IIdentityUserRepository>();
        if (users == null || items.Count == 0)
        {
            return;
        }

        var ids = items
            .Where(item => item.OwnerType == "User" && Guid.TryParse(item.OwnerId, out _))
            .Select(item => Guid.Parse(item.OwnerId))
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var found = await users.GetListByIdsAsync(ids);
        var names = found.ToDictionary(user => user.Id, DisplayName);
        foreach (var item in items)
        {
            if (item.OwnerType == "User" && Guid.TryParse(item.OwnerId, out var id) && names.TryGetValue(id, out var name))
            {
                item.OwnerDisplayName = name;
            }
        }
    }

    private static string DisplayName(IdentityUser user)
    {
        var full = string.Join(' ', new[] { user.Name, user.Surname }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return string.IsNullOrWhiteSpace(full) ? user.UserName : full;
    }

    [Authorize(SufiFinanceWalletsPermissions.ManualCredit)]
    public virtual async Task<WalletOperationResultDto> CreditAsync(Guid id, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var entry = wallet.Credit(_guidGenerator.Create(), input.Amount, "Manual", CurrentUser.Id?.ToString(),
            input.IdempotencyKey, Clock.Now, CurrentUser.Id, _guidGenerator.Create(), input.Reason);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry);
    }

    [Authorize(SufiFinanceWalletsPermissions.ManualDebit)]
    public virtual async Task<WalletOperationResultDto> DebitAsync(Guid id, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var entry = wallet.Debit(_guidGenerator.Create(), input.Amount, "Manual", CurrentUser.Id?.ToString(),
            input.IdempotencyKey, Clock.Now, CurrentUser.Id, _guidGenerator.Create(), input.Reason);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry);
    }

    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<WalletOperationResultDto> ReserveAsync(Guid id, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var reservation = wallet.Reserve(_guidGenerator.Create(), input.Amount, "Manual", CurrentUser.Id?.ToString(),
            input.IdempotencyKey, Clock.Now, null, _guidGenerator.Create());
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, reservation: reservation);
    }

    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<WalletOperationResultDto> SettleAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var reservation = wallet.Reservations.First(item => item.Id == reservationId);
        var amount = input.Amount > 0 ? input.Amount : reservation.RemainingAmount;
        var entry = wallet.SettleReservation(reservationId, _guidGenerator.Create(), amount, input.IdempotencyKey,
            Clock.Now, CurrentUser.Id, _guidGenerator.Create(), _guidGenerator.Create(), input.Reason);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry, reservation: wallet.Reservations.First(item => item.Id == reservationId));
    }

    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<WalletOperationResultDto> ReleaseAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var reservation = wallet.ReleaseReservation(reservationId, Clock.Now, _guidGenerator.Create(), input.Reason);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, reservation: reservation);
    }

    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<WalletOperationResultDto> ReverseAsync(Guid id, Guid entryId, ManualWalletAdjustmentDto input)
    {
        var wallet = await _repository.GetAsync(id, includeDetails: true);
        var entry = wallet.Reverse(entryId, _guidGenerator.Create(), input.IdempotencyKey, input.Reason,
            Clock.Now, CurrentUser.Id, _guidGenerator.Create());
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry);
    }
}

[ExposeServices(typeof(IWalletQueryIntegrationService), typeof(IWalletFundsIntegrationService))]
public class WalletIntegrationAppService : SufiApplicationService,
    IWalletQueryIntegrationService, IWalletFundsIntegrationService, ITransientDependency
{
    private readonly IWalletRepository _repository;
    private readonly IGuidGenerator _guidGenerator;

    public WalletIntegrationAppService(IWalletRepository repository, IGuidGenerator guidGenerator)
    {
        _repository = repository;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<WalletDto?> FindAsync(string ownerType, string ownerId, string currencyCode)
    {
        if (!await AuthorizationService.IsGrantedAsync(SufiFinanceWalletsPermissions.Admin)
            && (!string.Equals(ownerType, "User", StringComparison.Ordinal)
                || ownerId != CurrentUser.Id?.ToString()))
        {
            return null;
        }

        var wallet = await _repository.FindByOwnerAsync(CurrentTenant.Id, ownerType, ownerId, Normalize(currencyCode));
        return wallet == null ? null : WalletMapping.Map(wallet);
    }

    public virtual Task<WalletOperationResultDto> CreditAsync(WalletOperationDto input) =>
        ApplyAsync(input, (wallet, entryId, now) => WalletMapping.Result(wallet,
            entry: wallet.Credit(entryId, input.Amount, input.SourceType, input.SourceId, input.IdempotencyKey,
                now, CurrentUser.Id, _guidGenerator.Create(), input.Description)));

    public virtual Task<WalletOperationResultDto> DebitAsync(WalletOperationDto input) =>
        ApplyAsync(input, (wallet, entryId, now) => WalletMapping.Result(wallet,
            entry: wallet.Debit(entryId, input.Amount, input.SourceType, input.SourceId, input.IdempotencyKey,
                now, CurrentUser.Id, _guidGenerator.Create(), input.Description)));

    public virtual async Task<WalletOperationResultDto> ReserveAsync(ReserveFundsDto input)
    {
        var wallet = await GetOrCreateAsync(input);
        var reservation = wallet.Reserve(_guidGenerator.Create(), input.Amount, input.SourceType, input.SourceId,
            input.IdempotencyKey, Clock.Now, input.ExpiresAt, _guidGenerator.Create());
        await SaveAsync(wallet);
        return WalletMapping.Result(wallet, reservation: reservation);
    }

    public virtual async Task<WalletOperationResultDto> SettleAsync(SettleFundsDto input)
    {
        var wallet = await _repository.GetAsync(input.WalletId, includeDetails: true);
        var entry = wallet.SettleReservation(input.ReservationId, _guidGenerator.Create(), input.Amount,
            input.IdempotencyKey, Clock.Now, CurrentUser.Id, _guidGenerator.Create(), _guidGenerator.Create(), input.Description);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry,
            reservation: wallet.Reservations.First(item => item.Id == input.ReservationId));
    }

    public virtual async Task<WalletOperationResultDto> ReleaseAsync(ReleaseFundsDto input)
    {
        var wallet = await _repository.GetAsync(input.WalletId, includeDetails: true);
        var reservation = wallet.ReleaseReservation(input.ReservationId, Clock.Now, _guidGenerator.Create(), input.Reason);
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, reservation: reservation);
    }

    public virtual async Task<WalletOperationResultDto> ReverseAsync(ReverseEntryDto input)
    {
        var wallet = await _repository.GetAsync(input.WalletId, includeDetails: true);
        var entry = wallet.Reverse(input.EntryId, _guidGenerator.Create(), input.IdempotencyKey, input.Reason,
            Clock.Now, CurrentUser.Id, _guidGenerator.Create());
        await _repository.UpdateAsync(wallet, autoSave: true);
        return WalletMapping.Result(wallet, entry: entry);
    }

    public virtual async Task EnsureUserWalletAsync(Guid userId, string? currencyCode = null)
    {
        var currency = Normalize(string.IsNullOrWhiteSpace(currencyCode)
            ? await SettingProvider.GetOrNullAsync(SufiFinance.Settings.SufiFinanceSettings.DefaultCurrencyCode)
                ?? SufiFinance.Currencies.SufiFinanceCurrencyCodes.Irr
            : currencyCode);
        var ownerId = userId.ToString();
        if (await _repository.FindByOwnerAsync(CurrentTenant.Id, "User", ownerId, currency) != null)
        {
            return;
        }

        var wallet = new Wallet(_guidGenerator.Create(), CurrentTenant.Id, "User", ownerId, currency,
            _guidGenerator.Create(), Clock.Now);
        await _repository.InsertAsync(wallet, autoSave: true);
    }

    protected virtual async Task<WalletOperationResultDto> ApplyAsync(
        WalletOperationDto input,
        Func<Wallet, Guid, DateTime, WalletOperationResultDto> operation)
    {
        var wallet = await GetOrCreateAsync(input);
        var result = operation(wallet, _guidGenerator.Create(), Clock.Now);
        await SaveAsync(wallet);
        return result;
    }

    protected virtual async Task<Wallet> GetOrCreateAsync(WalletOperationDto input)
    {
        var currency = Normalize(input.CurrencyCode);
        var wallet = await _repository.FindByOwnerAsync(CurrentTenant.Id, input.OwnerType, input.OwnerId, currency);
        if (wallet != null) return wallet;
        wallet = new Wallet(_guidGenerator.Create(), CurrentTenant.Id, input.OwnerType, input.OwnerId, currency,
            _guidGenerator.Create(), Clock.Now);
        await _repository.InsertAsync(wallet, autoSave: true);
        return wallet;
    }

    protected virtual async Task SaveAsync(Wallet wallet)
    {
        if (await _repository.FindAsync(wallet.Id) != null)
        {
            await _repository.UpdateAsync(wallet, autoSave: true);
        }
    }

    private static string Normalize(string currency) => currency.Trim().ToUpperInvariant();
}

internal static class WalletMapping
{
    internal static WalletDto Map(Wallet wallet) => new()
    {
        Id = wallet.Id, OwnerType = wallet.OwnerType, OwnerId = wallet.OwnerId, CurrencyCode = wallet.CurrencyCode,
        Balance = wallet.Balance, ReservedAmount = wallet.ReservedAmount, AvailableBalance = wallet.AvailableBalance,
        Status = wallet.Status,
        Entries = wallet.Entries.OrderByDescending(item => item.OccurredAt).Select(item => new WalletEntryDto
        {
            Id = item.Id, EntryType = item.EntryType, Amount = item.Amount, BalanceAfter = item.BalanceAfter,
            SourceType = item.SourceType, SourceId = item.SourceId, ReservationId = item.ReservationId,
            ReversalOfEntryId = item.ReversalOfEntryId, Description = item.Description, OccurredAt = item.OccurredAt,
            PostingStatus = item.PostingStatus
        }).ToList(),
        Reservations = wallet.Reservations.OrderByDescending(item => item.CreatedAt).Select(item => new FundReservationDto
        {
            Id = item.Id, Amount = item.Amount, SettledAmount = item.SettledAmount, RemainingAmount = item.RemainingAmount,
            Status = item.Status, SourceType = item.SourceType, SourceId = item.SourceId, ExpiresAt = item.ExpiresAt,
            TerminalAt = item.TerminalAt, Reason = item.Reason, CreatedAt = item.CreatedAt
        }).ToList()
    };

    internal static WalletOperationResultDto Result(Wallet wallet, WalletEntry? entry = null, FundReservation? reservation = null) => new()
    {
        WalletId = wallet.Id, EntryId = entry?.Id, ReservationId = reservation?.Id,
        CurrencyCode = wallet.CurrencyCode, Amount = entry?.Amount ?? reservation?.Amount ?? 0,
        Balance = wallet.Balance, ReservedAmount = wallet.ReservedAmount, AvailableBalance = wallet.AvailableBalance,
        ReservationStatus = reservation?.Status
    };
}
