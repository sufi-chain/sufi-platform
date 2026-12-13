using System.Globalization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceVatSettingsReader : ITransientDependency
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingDefinitionManager _settingDefinitionManager;
    private readonly ILogger<InvoiceVatSettingsReader> _logger;

    public InvoiceVatSettingsReader(
        ISettingProvider settingProvider,
        ISettingDefinitionManager settingDefinitionManager,
        ILogger<InvoiceVatSettingsReader> logger)
    {
        _settingProvider = settingProvider;
        _settingDefinitionManager = settingDefinitionManager;
        _logger = logger;
    }

    public virtual async Task<(bool Enabled, decimal Percent)> ReadAsync(
        CancellationToken cancellationToken = default)
    {
        var enabled = await _settingProvider.IsTrueAsync(SufiFinanceSettings.VatEnabled);
        var raw = await _settingProvider.GetOrNullAsync(SufiFinanceSettings.VatPercent);
        var percent = await ParsePercentOrDefaultAsync(raw);
        return (enabled, percent);
    }

    private async Task<decimal> ParsePercentOrDefaultAsync(string? raw)
    {
        var definition = await _settingDefinitionManager.GetAsync(SufiFinanceSettings.VatPercent);
        var defaultRaw = definition.DefaultValue ?? "10";
        if (!decimal.TryParse(defaultRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var fallback))
        {
            fallback = 10m;
        }

        if (raw.IsNullOrWhiteSpace()
            || !decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            || parsed < 0m
            || parsed > 100m)
        {
            _logger.LogWarning(
                "Invalid SufiFinance.VatPercent value '{Raw}'; using setting default {Default}.",
                raw,
                fallback);
            return fallback;
        }

        return parsed;
    }
}
