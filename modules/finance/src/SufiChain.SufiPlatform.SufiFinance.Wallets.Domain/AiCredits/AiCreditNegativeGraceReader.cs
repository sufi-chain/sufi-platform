using System.Globalization;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets;

/// <summary>
/// Reads <see cref="SufiFinanceSettings.AiCreditNegativeGrace"/> for <see cref="AiCreditLedger.DebitUsage"/>.
/// The numeric default lives only on the setting definition.
/// </summary>
public class AiCreditNegativeGraceReader : ITransientDependency
{
    private readonly ISettingProvider _settings;

    public AiCreditNegativeGraceReader(ISettingProvider settings)
    {
        _settings = settings;
    }

    public virtual async Task<decimal> GetAsync()
    {
        var raw = await _settings.GetOrNullAsync(SufiFinanceSettings.AiCreditNegativeGrace);
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) || value < 0)
        {
            throw new BusinessException(SufiFinanceWalletsErrorCodes.InvalidAmount);
        }

        return AiCreditUnit.Round(value);
    }
}
