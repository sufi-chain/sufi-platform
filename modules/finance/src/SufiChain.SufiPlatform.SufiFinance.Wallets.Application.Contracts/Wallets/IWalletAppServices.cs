using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

public interface IWalletAppService : IApplicationService
{
    Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input);
    Task<WalletDto> GetAsync(Guid id);
}

public interface IAdminWalletAppService : IApplicationService
{
    Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input);
    Task<WalletDto> GetAsync(Guid id);
    Task<WalletOperationResultDto> CreditAsync(Guid id, ManualWalletAdjustmentDto input);
    Task<WalletOperationResultDto> DebitAsync(Guid id, ManualWalletAdjustmentDto input);
    Task<WalletOperationResultDto> ReserveAsync(Guid id, ManualWalletAdjustmentDto input);
    Task<WalletOperationResultDto> SettleAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input);
    Task<WalletOperationResultDto> ReleaseAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input);
    Task<WalletOperationResultDto> ReverseAsync(Guid id, Guid entryId, ManualWalletAdjustmentDto input);
}

public interface IWalletQueryIntegrationService : IApplicationService
{
    Task<WalletDto?> FindAsync(string ownerType, string ownerId, string currencyCode);
}

public interface IWalletFundsIntegrationService : IApplicationService
{
    Task<WalletOperationResultDto> CreditAsync(WalletOperationDto input);
    Task<WalletOperationResultDto> DebitAsync(WalletOperationDto input);
    Task<WalletOperationResultDto> ReserveAsync(ReserveFundsDto input);
    Task<WalletOperationResultDto> SettleAsync(SettleFundsDto input);
    Task<WalletOperationResultDto> ReleaseAsync(ReleaseFundsDto input);
    Task<WalletOperationResultDto> ReverseAsync(ReverseEntryDto input);
    Task EnsureUserWalletAsync(Guid userId, string? currencyCode = null);
}
