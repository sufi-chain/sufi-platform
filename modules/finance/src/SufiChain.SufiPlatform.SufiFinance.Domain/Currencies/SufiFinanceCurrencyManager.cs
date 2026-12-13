using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class SufiFinanceCurrencyManager : DomainService
{
    private readonly ISufiFinanceCurrencyRepository _repository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;

    public SufiFinanceCurrencyManager(ISufiFinanceCurrencyRepository repository, IGuidGenerator guidGenerator, ICurrentTenant currentTenant)
    {
        _repository = repository;
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
    }

    public async Task<Currency> CreateAsync(string code, string name, string symbol, int precision,
        CurrencyRoundingMode roundingMode, string? baseUnitCode, decimal baseUnitRatio)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        if (await _repository.FindByCodeAsync(normalizedCode) is not null)
        {
            throw new BusinessException(SufiFinanceErrorCodes.CurrencyCodeAlreadyExists).WithData("Code", normalizedCode);
        }

        return new Currency(_guidGenerator.Create(), _currentTenant.Id, normalizedCode, name, symbol, precision,
            roundingMode, baseUnitCode: baseUnitCode, baseUnitRatio: baseUnitRatio);
    }
}
