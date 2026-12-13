using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Settings;

public class FinanceSettingsDto
{
    public bool VatEnabled { get; set; }

    public decimal VatPercent { get; set; }

    /// <summary>Invoice print page. Stays off until an administrator saves it.</summary>
    public bool InvoicePrintEnabled { get; set; }

    public string DefaultCurrencyCode { get; set; } = string.Empty;

    public string DisplayCurrencyCode { get; set; } = string.Empty;

    public decimal AiCreditNegativeGrace { get; set; }

    /// <summary>
    /// <see cref="OrphanedPaymentDispositions.None"/> until an operator turns it on.
    /// </summary>
    public string OrphanedPaymentDisposition { get; set; } = OrphanedPaymentDispositions.None;

    /// <summary>
    /// Host manual rial-per-USD rate. Zero means unset. Tenants do not receive this value.
    /// </summary>
    public decimal UsdToIrrRate { get; set; }

    /// <summary>UTC time of the last host save. Null while <see cref="UsdToIrrRate"/> is unset.</summary>
    public DateTime? UsdToIrrRateUpdatedAt { get; set; }
}

public interface IFinanceSettingsAppService : IApplicationService
{
    Task<FinanceSettingsDto> GetAsync();

    Task UpdateAsync(FinanceSettingsDto input);
}
