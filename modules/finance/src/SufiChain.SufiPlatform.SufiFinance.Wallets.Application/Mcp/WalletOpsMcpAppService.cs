using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Mcp;

[Authorize]
public class WalletOpsMcpAppService : SufiApplicationService
{
    private const int MaxResults = 50;

    protected IAdminWalletAppService Wallets { get; }

    public WalletOpsMcpAppService(IAdminWalletAppService wallets)
    {
        Wallets = wallets;
    }

    [SufiAiMcpTool(WalletOpsHooshvareKeys.Tools.ListWallets,
        "Lists wallets and balances. Does not credit, debit, settle, or release funds.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<object> ListWalletsAsync(string? filter = null, string? currencyCode = null)
    {
        var page = await Wallets.GetListAsync(new GetWalletsInput
        {
            Filter = filter,
            CurrencyCode = currencyCode,
            MaxResultCount = MaxResults
        });
        return new
        {
            page.TotalCount,
            Items = page.Items.Select(wallet => MapWallet(wallet, includeHistory: false)).ToList()
        };
    }

    [SufiAiMcpTool(WalletOpsHooshvareKeys.Tools.GetWallet,
        "Returns one wallet with entries and reservations. Does not move funds.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinanceWalletsPermissions.Admin)]
    public virtual async Task<object> GetWalletAsync(Guid id) => MapWallet(await Wallets.GetAsync(id), includeHistory: true);

    private static object MapWallet(WalletDto wallet, bool includeHistory) => new
    {
        wallet.Id,
        wallet.OwnerType,
        wallet.OwnerId,
        wallet.CurrencyCode,
        wallet.Balance,
        wallet.ReservedAmount,
        wallet.AvailableBalance,
        Status = wallet.Status.ToString(),
        Entries = includeHistory
            ? wallet.Entries.Select(entry => new
            {
                entry.Id,
                EntryType = entry.EntryType.ToString(),
                entry.Amount,
                entry.BalanceAfter,
                entry.SourceType,
                entry.SourceId,
                entry.OccurredAt,
                entry.Description
            }).ToList()
            : null,
        Reservations = includeHistory
            ? wallet.Reservations.Select(reservation => new
            {
                reservation.Id,
                reservation.Amount,
                reservation.SettledAmount,
                reservation.RemainingAmount,
                Status = reservation.Status.ToString(),
                reservation.ExpiresAt,
                reservation.Reason
            }).ToList()
            : null
    };
}
