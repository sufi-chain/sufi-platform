using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Controllers;

[Route("api/finance/wallets")]
public class WalletController : SufiControllerBase, IWalletAppService
{
    private readonly IWalletAppService _appService;
    public WalletController(IWalletAppService appService) => _appService = appService;
    [HttpGet] public virtual Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input) => _appService.GetListAsync(input);
    [HttpGet("{id:guid}")] public virtual Task<WalletDto> GetAsync(Guid id) => _appService.GetAsync(id);
}

[Route("api/finance/admin/wallets")]
public class AdminWalletController : SufiControllerBase, IAdminWalletAppService
{
    private readonly IAdminWalletAppService _appService;
    public AdminWalletController(IAdminWalletAppService appService) => _appService = appService;
    [HttpGet] public virtual Task<PagedResultDto<WalletDto>> GetListAsync(GetWalletsInput input) => _appService.GetListAsync(input);
    [HttpGet("{id:guid}")] public virtual Task<WalletDto> GetAsync(Guid id) => _appService.GetAsync(id);
    [HttpPost("{id:guid}/credit")] public virtual Task<WalletOperationResultDto> CreditAsync(Guid id, ManualWalletAdjustmentDto input) => _appService.CreditAsync(id, input);
    [HttpPost("{id:guid}/debit")] public virtual Task<WalletOperationResultDto> DebitAsync(Guid id, ManualWalletAdjustmentDto input) => _appService.DebitAsync(id, input);
    [HttpPost("{id:guid}/reserve")] public virtual Task<WalletOperationResultDto> ReserveAsync(Guid id, ManualWalletAdjustmentDto input) => _appService.ReserveAsync(id, input);
    [HttpPost("{id:guid}/settle/{reservationId:guid}")] public virtual Task<WalletOperationResultDto> SettleAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input) => _appService.SettleAsync(id, reservationId, input);
    [HttpPost("{id:guid}/release/{reservationId:guid}")] public virtual Task<WalletOperationResultDto> ReleaseAsync(Guid id, Guid reservationId, ManualWalletAdjustmentDto input) => _appService.ReleaseAsync(id, reservationId, input);
    [HttpPost("{id:guid}/reverse/{entryId:guid}")] public virtual Task<WalletOperationResultDto> ReverseAsync(Guid id, Guid entryId, ManualWalletAdjustmentDto input) => _appService.ReverseAsync(id, entryId, input);
}

/// <summary>
/// SEC-20: authorize the HTTP surface only. Event handlers and other in-process
/// callers keep using <see cref="IWalletFundsIntegrationService"/> without a user.
/// </summary>
[Authorize(SufiFinanceWalletsPermissions.Admin)]
[Route("api/finance/wallet-funds")]
public class WalletFundsIntegrationController : SufiControllerBase, IWalletFundsIntegrationService
{
    private readonly IWalletFundsIntegrationService _service;
    public WalletFundsIntegrationController(IWalletFundsIntegrationService service) => _service = service;
    [HttpPost("credit")] public virtual Task<WalletOperationResultDto> CreditAsync(WalletOperationDto input) => _service.CreditAsync(input);
    [HttpPost("debit")] public virtual Task<WalletOperationResultDto> DebitAsync(WalletOperationDto input) => _service.DebitAsync(input);
    [HttpPost("reserve")] public virtual Task<WalletOperationResultDto> ReserveAsync(ReserveFundsDto input) => _service.ReserveAsync(input);
    [HttpPost("settle")] public virtual Task<WalletOperationResultDto> SettleAsync(SettleFundsDto input) => _service.SettleAsync(input);
    [HttpPost("release")] public virtual Task<WalletOperationResultDto> ReleaseAsync(ReleaseFundsDto input) => _service.ReleaseAsync(input);
    [HttpPost("reverse")] public virtual Task<WalletOperationResultDto> ReverseAsync(ReverseEntryDto input) => _service.ReverseAsync(input);
    [HttpPost("ensure-user")] public virtual Task EnsureUserWalletAsync(Guid userId, string? currencyCode = null) =>
        _service.EnsureUserWalletAsync(userId, currencyCode);
}

[Authorize]
[Route("api/finance/wallet-query")]
public class WalletQueryIntegrationController : SufiControllerBase, IWalletQueryIntegrationService
{
    private readonly IWalletQueryIntegrationService _service;
    public WalletQueryIntegrationController(IWalletQueryIntegrationService service) => _service = service;
    [HttpGet("find")]
    public virtual Task<WalletDto?> FindAsync([FromQuery] string ownerType, [FromQuery] string ownerId, [FromQuery] string currencyCode) =>
        _service.FindAsync(ownerType, ownerId, currencyCode);
}
