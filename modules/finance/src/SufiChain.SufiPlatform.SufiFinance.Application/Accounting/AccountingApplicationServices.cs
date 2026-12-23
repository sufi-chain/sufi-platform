using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using Volo.Abp;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

[Authorize(SufiFinanceAccountingPermissions.View)]
public class ChartOfAccountsAppService : SufiApplicationService, IChartOfAccountsAppService
{
    private readonly IChartOfAccountsRepository _repository;

    public ChartOfAccountsAppService(IChartOfAccountsRepository repository) => _repository = repository;

    public async Task<PagedResultDto<ChartOfAccountsDto>> GetListAsync(GetAccountingListInput input)
    {
        var items = await _repository.GetListAsync(input.Filter, input.SkipCount, input.MaxResultCount, input.Sorting);
        return new PagedResultDto<ChartOfAccountsDto>(
            await _repository.GetCountAsync(input.Filter), items.Select(Map).ToList());
    }

    public async Task<ChartOfAccountsDto> GetAsync(Guid id) => Map(await _repository.GetAsync(id));

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public async Task<ChartOfAccountsDto> CreateAsync(CreateChartOfAccountsDto input)
    {
        var entity = new ChartOfAccounts(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.BaseCurrencyCode);
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public async Task<ChartOfAccountsDto> AddAccountAsync(Guid id, AddAccountDto input)
    {
        var entity = await _repository.GetAsync(id, includeDetails: true);
        entity.AddAccount(GuidGenerator.Create(), input.Code, input.Name, input.Type, input.ParentId, input.IsPostingAllowed);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public Task<ChartOfAccountsDto> RenameAccountAsync(Guid id, Guid accountId, RenameAccountDto input) =>
        UpdateAsync(id, chart => chart.RenameAccount(accountId, input.Name));

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public Task<ChartOfAccountsDto> MoveAccountAsync(Guid id, Guid accountId, MoveAccountDto input) =>
        UpdateAsync(id, chart => chart.MoveAccount(accountId, input.ParentId));

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public Task<ChartOfAccountsDto> SetPostingAllowedAsync(Guid id, Guid accountId, SetPostingAllowedDto input) =>
        UpdateAsync(id, chart => chart.SetPostingAllowed(accountId, input.IsPostingAllowed));

    [Authorize(SufiFinanceAccountingPermissions.ManageChart)]
    public Task<ChartOfAccountsDto> SetAccountStatusAsync(Guid id, Guid accountId, bool isActive) =>
        UpdateAsync(id, chart => { if (isActive) chart.ActivateAccount(accountId); else chart.DeactivateAccount(accountId); });

    private async Task<ChartOfAccountsDto> UpdateAsync(Guid id, Action<ChartOfAccounts> action)
    {
        var entity = await _repository.GetAsync(id, includeDetails: true);
        action(entity);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    internal static ChartOfAccountsDto Map(ChartOfAccounts entity) => new()
    {
        Id = entity.Id, Name = entity.Name, BaseCurrencyCode = entity.BaseCurrencyCode,
        Accounts = entity.Accounts.Select(item => new AccountDto
        {
            Id = item.Id, ChartOfAccountsId = item.ChartOfAccountsId, ParentId = item.ParentId,
            Code = item.Code, Name = item.Name, Type = item.Type, Status = item.Status,
            IsPostingAllowed = item.IsPostingAllowed
        }).ToList()
    };
}

[Authorize(SufiFinanceAccountingPermissions.View)]
public class DimensionAppService : SufiApplicationService, IDimensionAppService
{
    private readonly IDimensionRepository _repository;

    public DimensionAppService(IDimensionRepository repository) => _repository = repository;

    public async Task<PagedResultDto<DimensionDto>> GetListAsync(GetAccountingListInput input)
    {
        var items = await _repository.GetListAsync(input.Filter, input.SkipCount, input.MaxResultCount, input.Sorting);
        return new PagedResultDto<DimensionDto>(
            await _repository.GetCountAsync(input.Filter), items.Select(Map).ToList());
    }

    public async Task<DimensionDto> GetAsync(Guid id) => Map(await _repository.GetAsync(id, includeDetails: true));

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public async Task<DimensionDto> CreateAsync(CreateDimensionDto input)
    {
        var entity = new Dimension(GuidGenerator.Create(), CurrentTenant.Id, input.Code, input.Name);
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public Task<DimensionDto> AddValueAsync(Guid id, AddDimensionValueDto input) =>
        UpdateAsync(id, dimension => dimension.AddValue(GuidGenerator.Create(), input.Code, input.Name));

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public Task<DimensionDto> RenameAsync(Guid id, RenameValueDto input) =>
        UpdateAsync(id, dimension => dimension.Rename(input.Name));

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public Task<DimensionDto> SetStatusAsync(Guid id, bool isActive) =>
        UpdateAsync(id, dimension => { if (isActive) dimension.Activate(); else dimension.Deactivate(); });

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public Task<DimensionDto> RenameValueAsync(Guid id, Guid valueId, RenameValueDto input) =>
        UpdateAsync(id, dimension => dimension.RenameValue(valueId, input.Name));

    [Authorize(SufiFinanceAccountingPermissions.ManageDimensions)]
    public Task<DimensionDto> SetValueStatusAsync(Guid id, Guid valueId, bool isActive) =>
        UpdateAsync(id, dimension => { if (isActive) dimension.ActivateValue(valueId); else dimension.DeactivateValue(valueId); });

    private async Task<DimensionDto> UpdateAsync(Guid id, Action<Dimension> action)
    {
        var entity = await _repository.GetAsync(id, includeDetails: true);
        action(entity);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    internal static DimensionDto Map(Dimension entity) => new()
    {
        Id = entity.Id, Code = entity.Code, Name = entity.Name, Status = entity.Status,
        Values = entity.Values.Select(item => new DimensionValueDto
        {
            Id = item.Id, DimensionId = item.DimensionId, Code = item.Code, Name = item.Name, Status = item.Status
        }).ToList()
    };
}

[Authorize(SufiFinanceAccountingPermissions.View)]
public class FiscalYearAppService : SufiApplicationService, IFiscalYearAppService
{
    private readonly IFiscalYearRepository _repository;

    public FiscalYearAppService(IFiscalYearRepository repository) => _repository = repository;

    public async Task<PagedResultDto<FiscalYearDto>> GetListAsync(GetAccountingListInput input)
    {
        var items = await _repository.GetListAsync(input.Filter, input.SkipCount, input.MaxResultCount, input.Sorting);
        return new PagedResultDto<FiscalYearDto>(
            await _repository.GetCountAsync(input.Filter), items.Select(Map).ToList());
    }

    public async Task<FiscalYearDto> GetAsync(Guid id) => Map(await _repository.GetAsync(id, includeDetails: true));

    [Authorize(SufiFinanceAccountingPermissions.ManageFiscalPeriods)]
    public async Task<FiscalYearDto> CreateAsync(CreateFiscalYearDto input)
    {
        var entity = new FiscalYear(GuidGenerator.Create(), CurrentTenant.Id, input.Name, input.StartDate, input.EndDate);
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageFiscalPeriods)]
    public Task<FiscalYearDto> AddPeriodAsync(Guid id, AddFiscalPeriodDto input) =>
        UpdateAsync(id, year => year.AddPeriod(GuidGenerator.Create(), input.Name, input.StartDate, input.EndDate));

    [Authorize(SufiFinanceAccountingPermissions.ManageFiscalPeriods)]
    public Task<FiscalYearDto> SetPeriodStatusAsync(Guid id, Guid periodId, FiscalPeriodStatus status) =>
        UpdateAsync(id, year =>
        {
            if (status == FiscalPeriodStatus.Open) year.ReopenPeriod(periodId);
            else if (status == FiscalPeriodStatus.Closed) year.ClosePeriod(periodId);
            else year.LockPeriod(periodId);
        });

    private async Task<FiscalYearDto> UpdateAsync(Guid id, Action<FiscalYear> action)
    {
        var entity = await _repository.GetAsync(id, includeDetails: true);
        action(entity);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    internal static FiscalYearDto Map(FiscalYear entity) => new()
    {
        Id = entity.Id, Name = entity.Name, StartDate = entity.StartDate, EndDate = entity.EndDate,
        Periods = entity.Periods.Select(item => new FiscalPeriodDto
        {
            Id = item.Id, FiscalYearId = item.FiscalYearId, Name = item.Name,
            StartDate = item.StartDate, EndDate = item.EndDate, Status = item.Status
        }).ToList()
    };
}

[Authorize(SufiFinanceAccountingPermissions.View)]
public class JournalAppService : SufiApplicationService, IJournalAppService
{
    private readonly IJournalRepository _repository;

    public JournalAppService(IJournalRepository repository) => _repository = repository;

    public async Task<PagedResultDto<JournalDto>> GetListAsync(GetAccountingListInput input)
    {
        var items = await _repository.GetListAsync(input.Filter, input.SkipCount, input.MaxResultCount, input.Sorting);
        return new PagedResultDto<JournalDto>(
            await _repository.GetCountAsync(input.Filter), items.Select(Map).ToList());
    }

    public async Task<JournalDto> GetAsync(Guid id) => Map(await _repository.GetAsync(id));

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public async Task<JournalDto> CreateAsync(CreateJournalDto input)
    {
        var entity = new Journal(GuidGenerator.Create(), CurrentTenant.Id, input.Code, input.Name);
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public Task<JournalDto> RenameAsync(Guid id, RenameJournalDto input) =>
        UpdateAsync(id, journal => journal.Rename(input.Name));

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var entity = await _repository.GetAsync(id);
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _repository.UpdateAsync(entity, autoSave: true);
    }

    private async Task<JournalDto> UpdateAsync(Guid id, Action<Journal> action)
    {
        var entity = await _repository.GetAsync(id);
        action(entity);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    internal static JournalDto Map(Journal entity) => new()
    {
        Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive
    };
}

[Authorize(SufiFinanceAccountingPermissions.View)]
public class PostingRuleAppService : SufiApplicationService, IPostingRuleAppService
{
    private readonly IPostingRuleRepository _repository;

    public PostingRuleAppService(IPostingRuleRepository repository) => _repository = repository;

    public async Task<PagedResultDto<PostingRuleDto>> GetListAsync(GetAccountingListInput input)
    {
        var query = ApplyFilter(await _repository.WithDetailsAsync(), input.Filter);
        var total = await AsyncExecuter.LongCountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query
            .OrderBy(item => item.RuleKey)
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount));
        return new PagedResultDto<PostingRuleDto>(total, items.Select(Map).ToList());
    }

    public async Task<PostingRuleDto> GetAsync(Guid id) =>
        Map(await _repository.GetAsync(id));

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public async Task<PostingRuleDto> CreateAsync(CreatePostingRuleDto input)
    {
        var key = input.RuleKey.Trim().ToUpperInvariant();
        if (await _repository.FindByRuleKeyAsync(key) != null)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
                .WithData("RuleKey", key);
        }

        var entity = new PostingRule(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.RuleKey,
            input.SourceType,
            input.Name,
            input.JournalId,
            input.Lines.Select(ToLine));
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public async Task<PostingRuleDto> ReplaceLinesAsync(Guid id, ReplacePostingRuleLinesDto input)
    {
        var entity = await _repository.GetAsync(id);
        entity.ReplaceLines(input.Lines.Select(ToLine));
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinanceAccountingPermissions.ManageJournals)]
    public async Task SetStatusAsync(Guid id, bool isActive)
    {
        var entity = await _repository.GetAsync(id);
        if (isActive)
        {
            entity.Activate();
        }
        else
        {
            entity.Deactivate();
        }

        await _repository.UpdateAsync(entity, autoSave: true);
    }

    private static IQueryable<PostingRule> ApplyFilter(IQueryable<PostingRule> query, string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? query
            : query.Where(item => item.RuleKey.Contains(filter!) || item.Name.Contains(filter!) || item.SourceType.Contains(filter!));

    private static PostingRuleLine ToLine(CreatePostingRuleLineDto line) =>
        new(line.AccountId, line.Side, line.AmountMultiplier);

    private static PostingRuleDto Map(PostingRule entity) => new()
    {
        Id = entity.Id,
        RuleKey = entity.RuleKey,
        SourceType = entity.SourceType,
        Name = entity.Name,
        JournalId = entity.JournalId,
        IsActive = entity.IsActive,
        Lines = entity.Lines.Select(line => new PostingRuleLineDto
        {
            AccountId = line.AccountId,
            Side = line.Side,
            AmountMultiplier = line.AmountMultiplier
        }).ToList()
    };
}
