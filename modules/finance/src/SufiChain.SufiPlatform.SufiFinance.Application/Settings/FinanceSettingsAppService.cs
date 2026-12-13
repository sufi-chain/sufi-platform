using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using SufiChain.SufiPlatform.SufiFinance.Permissions;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiFinance.Settings;

/// <summary>
/// Saves Finance tenant settings through ABP setting management.
/// Issued invoices keep the VAT rate frozen at issue; this service only changes the current setting.
/// </summary>
[Authorize(SufiFinancePermissions.Settings.Manage)]
public class FinanceSettingsAppService : SufiApplicationService, IFinanceSettingsAppService
{
    private readonly ISettingProvider _settingProvider;
    private readonly ISettingManager _settingManager;

    public FinanceSettingsAppService(ISettingProvider settingProvider, ISettingManager settingManager)
    {
        LocalizationResource = typeof(SufiFinanceResource);
        _settingProvider = settingProvider;
        _settingManager = settingManager;
    }

    public virtual async Task<FinanceSettingsDto> GetAsync()
    {
        return new FinanceSettingsDto
        {
            VatEnabled = await _settingProvider.IsTrueAsync(SufiFinanceSettings.VatEnabled),
            VatPercent = await ReadDecimalAsync(SufiFinanceSettings.VatPercent, 10m),
            InvoicePrintEnabled = await _settingProvider.IsTrueAsync(SufiFinanceSettings.InvoicePrintEnabled),
            DefaultCurrencyCode = await ReadCurrencyAsync(SufiFinanceSettings.DefaultCurrencyCode, SufiFinanceCurrencyCodes.Irr),
            DisplayCurrencyCode = await ReadCurrencyAsync(SufiFinanceSettings.DisplayCurrencyCode, SufiFinanceCurrencyCodes.Irt),
            AiCreditNegativeGrace = AiCreditUnit.Round(await ReadDecimalAsync(SufiFinanceSettings.AiCreditNegativeGrace, 2m)),
            OrphanedPaymentDisposition = OrphanedPaymentDispositions.Normalize(
                await _settingProvider.GetOrNullAsync(SufiFinanceSettings.OrphanedPaymentDisposition)),
            UsdToIrrRate = CurrentTenant.Id.HasValue ? 0m : await ReadUsdToIrrRateAsync(),
            UsdToIrrRateUpdatedAt = CurrentTenant.Id.HasValue ? null : await ReadUsdToIrrUpdatedAtAsync()
        };
    }

    public virtual async Task UpdateAsync(FinanceSettingsDto input)
    {
        var vatPercent = input.VatPercent;
        var grace = AiCreditUnit.Round(input.AiCreditNegativeGrace);
        var defaultCurrency = NormalizeCurrency(input.DefaultCurrencyCode, nameof(FinanceSettingsDto.DefaultCurrencyCode));
        var displayCurrency = NormalizeCurrency(input.DisplayCurrencyCode, nameof(FinanceSettingsDto.DisplayCurrencyCode));

        if (vatPercent < 0m || vatPercent > 100m)
        {
            throw Validation(nameof(FinanceSettingsDto.VatPercent), L["Settings:Finance:VatPercent:Invalid"].Value);
        }

        if (!CurrentTenant.Id.HasValue && grace < 0m)
        {
            throw Validation(nameof(FinanceSettingsDto.AiCreditNegativeGrace), L["Settings:Finance:AiCreditGrace:Invalid"].Value);
        }

        if (!CurrentTenant.Id.HasValue && input.UsdToIrrRate < 0m)
        {
            throw Validation(nameof(FinanceSettingsDto.UsdToIrrRate), L["Settings:Finance:UsdToIrrRate:Invalid"].Value);
        }

        var disposition = OrphanedPaymentDispositions.Normalize(input.OrphanedPaymentDisposition);
        if (!OrphanedPaymentDispositions.IsKnown(disposition))
        {
            throw Validation(
                nameof(FinanceSettingsDto.OrphanedPaymentDisposition),
                L["Settings:Finance:OrphanedPayment:Invalid"].Value);
        }

        await SetAsync(SufiFinanceSettings.VatEnabled, input.VatEnabled ? "true" : "false");
        await SetAsync(SufiFinanceSettings.VatPercent, vatPercent.ToString(CultureInfo.InvariantCulture));
        await SetAsync(SufiFinanceSettings.InvoicePrintEnabled, input.InvoicePrintEnabled ? "true" : "false");
        await SetAsync(SufiFinanceSettings.DefaultCurrencyCode, defaultCurrency);
        await SetAsync(SufiFinanceSettings.DisplayCurrencyCode, displayCurrency);
        await SetAsync(SufiFinanceSettings.OrphanedPaymentDisposition, disposition);

        if (CurrentTenant.Id.HasValue)
        {
            return;
        }

        await _settingManager.SetGlobalAsync(
            SufiFinanceSettings.AiCreditNegativeGrace,
            grace.ToString("0.00", CultureInfo.InvariantCulture));
        await SaveUsdToIrrRateAsync(input.UsdToIrrRate);
    }

    private async Task<decimal> ReadUsdToIrrRateAsync() =>
        UsdIrrManualRate.ParseIrrPerUsd(await _settingProvider.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRate)) ?? 0m;

    private async Task<DateTime?> ReadUsdToIrrUpdatedAtAsync()
    {
        var raw = await _settingProvider.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRateUpdatedAt);
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var updated)
            ? updated
            : null;
    }

    /// <summary>Zero clears the host rate. A positive value freezes the previous invoices and applies to the next payment.</summary>
    private async Task SaveUsdToIrrRateAsync(decimal rate)
    {
        if (rate == 0m)
        {
            await _settingManager.SetGlobalAsync(SufiFinanceSettings.UsdToIrrRate, string.Empty);
            await _settingManager.SetGlobalAsync(SufiFinanceSettings.UsdToIrrRateUpdatedAt, string.Empty);
            return;
        }

        await _settingManager.SetGlobalAsync(SufiFinanceSettings.UsdToIrrRate, UsdIrrManualRate.Format(rate));
        await _settingManager.SetGlobalAsync(
            SufiFinanceSettings.UsdToIrrRateUpdatedAt,
            Clock.Now.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
    }

    private async Task<decimal> ReadDecimalAsync(string name, decimal fallback)
    {
        var raw = await _settingProvider.GetOrNullAsync(name);
        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }

    private async Task<string> ReadCurrencyAsync(string name, string fallback)
    {
        var raw = await _settingProvider.GetOrNullAsync(name);
        return string.IsNullOrWhiteSpace(raw) ? fallback : raw.Trim().ToUpperInvariant();
    }

    private async Task SetAsync(string name, string value)
    {
        await _settingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }

    private string NormalizeCurrency(string? value, string member)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length is < 3 or > 8 || normalized.Any(character => !char.IsAsciiLetter(character)))
        {
            throw Validation(member, L["Settings:Finance:Currency:Invalid"].Value);
        }

        return normalized;
    }

    private AbpValidationException Validation(string member, string message)
    {
        return new AbpValidationException(message, new List<ValidationResult>
        {
            new(message, [member])
        });
    }
}
