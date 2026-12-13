using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IChartOfAccountsAppService : IApplicationService
{
    Task<PagedResultDto<ChartOfAccountsDto>> GetListAsync(GetAccountingListInput input);
    Task<ChartOfAccountsDto> GetAsync(Guid id);
    Task<ChartOfAccountsDto> CreateAsync(CreateChartOfAccountsDto input);
    Task<ChartOfAccountsDto> AddAccountAsync(Guid id, AddAccountDto input);
    Task<ChartOfAccountsDto> RenameAccountAsync(Guid id, Guid accountId, RenameAccountDto input);
    Task<ChartOfAccountsDto> MoveAccountAsync(Guid id, Guid accountId, MoveAccountDto input);
    Task<ChartOfAccountsDto> SetPostingAllowedAsync(Guid id, Guid accountId, SetPostingAllowedDto input);
    Task<ChartOfAccountsDto> SetAccountStatusAsync(Guid id, Guid accountId, bool isActive);
}

public interface IDimensionAppService : IApplicationService
{
    Task<PagedResultDto<DimensionDto>> GetListAsync(GetAccountingListInput input);
    Task<DimensionDto> GetAsync(Guid id);
    Task<DimensionDto> CreateAsync(CreateDimensionDto input);
    Task<DimensionDto> AddValueAsync(Guid id, AddDimensionValueDto input);
    Task<DimensionDto> RenameAsync(Guid id, RenameValueDto input);
    Task<DimensionDto> SetStatusAsync(Guid id, bool isActive);
    Task<DimensionDto> RenameValueAsync(Guid id, Guid valueId, RenameValueDto input);
    Task<DimensionDto> SetValueStatusAsync(Guid id, Guid valueId, bool isActive);
}

public interface IFiscalYearAppService : IApplicationService
{
    Task<PagedResultDto<FiscalYearDto>> GetListAsync(GetAccountingListInput input);
    Task<FiscalYearDto> GetAsync(Guid id);
    Task<FiscalYearDto> CreateAsync(CreateFiscalYearDto input);
    Task<FiscalYearDto> AddPeriodAsync(Guid id, AddFiscalPeriodDto input);
    Task<FiscalYearDto> SetPeriodStatusAsync(Guid id, Guid periodId, FiscalPeriodStatus status);
}

public interface IJournalAppService : IApplicationService
{
    Task<PagedResultDto<JournalDto>> GetListAsync(GetAccountingListInput input);
    Task<JournalDto> GetAsync(Guid id);
    Task<JournalDto> CreateAsync(CreateJournalDto input);
    Task<JournalDto> RenameAsync(Guid id, RenameJournalDto input);
    Task SetStatusAsync(Guid id, bool isActive);
}

public interface IPostingRuleAppService : IApplicationService
{
    Task<PagedResultDto<PostingRuleDto>> GetListAsync(GetAccountingListInput input);
    Task<PostingRuleDto> GetAsync(Guid id);
    Task<PostingRuleDto> CreateAsync(CreatePostingRuleDto input);
    Task<PostingRuleDto> ReplaceLinesAsync(Guid id, ReplacePostingRuleLinesDto input);
    Task SetStatusAsync(Guid id, bool isActive);
}
