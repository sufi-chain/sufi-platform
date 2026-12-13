using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Settings;

public class SufiFinanceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        var negativeGrace = HostOnly(
            SufiFinanceSettings.AiCreditNegativeGrace,
            "2.00");
        // sufi-chain#408: empty until the host sets a manual USD→IRR rate. Not a tenant override.
        var usdToIrr = HostOnly(SufiFinanceSettings.UsdToIrrRate, string.Empty);
        var usdToIrrUpdatedAt = HostOnly(SufiFinanceSettings.UsdToIrrRateUpdatedAt, string.Empty);

        context.Add(
            new SettingDefinition(SufiFinanceSettings.DefaultCurrencyCode, SufiFinanceCurrencyCodes.Irr, isVisibleToClients: true),
            new SettingDefinition(SufiFinanceSettings.DisplayCurrencyCode, SufiFinanceCurrencyCodes.Irt, isVisibleToClients: true),
            new SettingDefinition(SufiFinanceSettings.VatEnabled, "true", isVisibleToClients: true),
            new SettingDefinition(SufiFinanceSettings.VatPercent, "10", isVisibleToClients: true),
            new SettingDefinition(SufiFinanceSettings.InvoicePrintEnabled, "false", isVisibleToClients: true),
            new SettingDefinition(
                SufiFinanceSettings.OrphanedPaymentDisposition,
                OrphanedPaymentDispositions.None,
                isVisibleToClients: false),
            negativeGrace,
            usdToIrr,
            usdToIrrUpdatedAt
        );
    }

    /// <summary>Host global value only. A tenant cannot store or override it.</summary>
    private static SettingDefinition HostOnly(string name, string defaultValue)
    {
        var definition = new SettingDefinition(name, defaultValue, isVisibleToClients: false);
        definition.Providers.Add(DefaultValueSettingValueProvider.ProviderName);
        definition.Providers.Add(ConfigurationSettingValueProvider.ProviderName);
        definition.Providers.Add(GlobalSettingValueProvider.ProviderName);
        return definition;
    }
}
