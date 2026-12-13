using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.Authorization;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

/// <summary>
/// sufi-chain#483: the currency picker's data source. The class needs a signed-in user; the method then needs any one
/// of <see cref="SufiFinanceCurrencyLookupOptions.ReadPermissions"/> (Currencies.Default by default; exchange rates
/// add their view permission). Returns active currencies only, ordered by code.
/// </summary>
[Authorize]
public class SufiFinanceCurrencyLookupAppService : SufiApplicationService, ISufiFinanceCurrencyLookupAppService
{
    public const int MaxCurrencies = 1000;

    private readonly ISufiFinanceCurrencyRepository _repository;
    private readonly IOptions<SufiFinanceCurrencyLookupOptions> _options;

    public SufiFinanceCurrencyLookupAppService(ISufiFinanceCurrencyRepository repository, IOptions<SufiFinanceCurrencyLookupOptions> options)
    {
        _repository = repository;
        _options = options;
    }

    public virtual async Task<ListResultDto<CurrencyDto>> GetActiveListAsync()
    {
        var permissions = _options.Value.ReadPermissions.ToArray();
        if (permissions.Length == 0 || !await AuthorizationService.IsGrantedAnyAsync(permissions))
        {
            throw new AbpAuthorizationException(code: AbpAuthorizationErrorCodes.GivenPolicyHasNotGranted);
        }

        var entities = await _repository.GetListAsync(null, 0, MaxCurrencies, nameof(Currency.Code));
        return new ListResultDto<CurrencyDto>(entities
            .Where(entity => entity.IsActive)
            .OrderBy(entity => entity.Code, StringComparer.Ordinal)
            .Select(entity => new CurrencyDto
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
            })
            .ToList());
    }
}
