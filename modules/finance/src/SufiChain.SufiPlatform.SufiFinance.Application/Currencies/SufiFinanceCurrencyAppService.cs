using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

[Authorize(SufiFinancePermissions.Currencies.Default)]
public class SufiFinanceCurrencyAppService : SufiApplicationService, ISufiFinanceCurrencyAppService
{
    private readonly ISufiFinanceCurrencyRepository _repository;
    private readonly SufiFinanceCurrencyManager _manager;

    public SufiFinanceCurrencyAppService(ISufiFinanceCurrencyRepository repository, SufiFinanceCurrencyManager manager)
    {
        _repository = repository;
        _manager = manager;
        LocalizationResource = typeof(SufiFinanceResource);
    }

    public async Task<CurrencyDto> GetAsync(Guid id) => Map(await _repository.GetAsync(id));

    public async Task<PagedResultDto<CurrencyDto>> GetListAsync(GetCurrencyListInput input)
    {
        var sorting = input.Sorting.IsNullOrWhiteSpace() ? nameof(Currency.Code) : input.Sorting!;
        var entities = await _repository.GetListAsync(input.Filter, input.SkipCount, input.MaxResultCount, sorting);
        return new PagedResultDto<CurrencyDto>(
            await _repository.GetCountAsync(input.Filter),
            entities.Select(Map).ToList());
    }

    [Authorize(SufiFinancePermissions.Currencies.Create)]
    public async Task<CurrencyDto> CreateAsync(CreateUpdateCurrencyDto input)
    {
        var entity = await _manager.CreateAsync(input.Code, input.Name, input.Symbol, input.Precision,
            input.RoundingMode, input.BaseUnitCode, input.BaseUnitRatio);
        return Map(await _repository.InsertAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinancePermissions.Currencies.Edit)]
    public async Task<CurrencyDto> UpdateAsync(Guid id, CreateUpdateCurrencyDto input)
    {
        var entity = await _repository.GetAsync(id);
        entity.SetDetails(input.Name, input.Symbol, input.Precision, input.RoundingMode);
        entity.SetUnitRelationship(input.BaseUnitCode, input.BaseUnitRatio);
        return Map(await _repository.UpdateAsync(entity, autoSave: true));
    }

    [Authorize(SufiFinancePermissions.Currencies.ChangeStatus)]
    public async Task SetActiveAsync(Guid id, bool isActive)
    {
        var entity = await _repository.GetAsync(id);
        if (isActive)
        {
            entity.Activate(GuidGenerator.Create(), Clock.Now);
        }
        else
        {
            entity.Deactivate(GuidGenerator.Create(), Clock.Now);
        }
        await _repository.UpdateAsync(entity, autoSave: true);
    }

    [Authorize(SufiFinancePermissions.Currencies.Delete)]
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        if (await _repository.IsReferencedAsBaseUnitAsync(entity.Code, entity.Id))
        {
            throw new BusinessException(SufiFinanceErrorCodes.CurrencyInUse).WithData("Code", entity.Code);
        }

        await _repository.DeleteAsync(entity, autoSave: true);
    }

    private static CurrencyDto Map(Currency entity) => new()
    {
        Id = entity.Id,
        Code = entity.Code,
        Name = entity.Name,
        Symbol = entity.Symbol,
        Precision = entity.Precision,
        RoundingMode = entity.RoundingMode,
        IsActive = entity.IsActive,
        BaseUnitCode = entity.BaseUnitCode,
        BaseUnitRatio = entity.BaseUnitRatio
    };
}
