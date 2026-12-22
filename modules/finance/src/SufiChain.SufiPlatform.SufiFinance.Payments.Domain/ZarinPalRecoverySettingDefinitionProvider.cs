using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class ZarinPalRecoverySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            Define(ZarinPalRecoverySettings.Enabled, ZarinPalRecoverySettings.EnabledDefault),
            Define(ZarinPalRecoverySettings.HttpTimeoutSeconds, ZarinPalRecoverySettings.HttpTimeoutSecondsDefault),
            Define(ZarinPalRecoverySettings.VerifyRetryPeriodMinutes, ZarinPalRecoverySettings.VerifyRetryPeriodMinutesDefault),
            Define(ZarinPalRecoverySettings.VerifyRetryIdleMinutes, ZarinPalRecoverySettings.VerifyRetryIdleMinutesDefault),
            Define(ZarinPalRecoverySettings.MaximumVerifyAttempts, ZarinPalRecoverySettings.MaximumVerifyAttemptsDefault),
            Define(ZarinPalRecoverySettings.InquiryPeriodMinutes, ZarinPalRecoverySettings.InquiryPeriodMinutesDefault),
            Define(ZarinPalRecoverySettings.ExpiryScanPeriodSeconds, ZarinPalRecoverySettings.ExpiryScanPeriodSecondsDefault),
            Define(ZarinPalRecoverySettings.MinimumTimeoutMinutes, ZarinPalRecoverySettings.MinimumTimeoutMinutesDefault),
            Define(ZarinPalRecoverySettings.ExpiryReverifyAttempts, ZarinPalRecoverySettings.ExpiryReverifyAttemptsDefault),
            Define(ZarinPalRecoverySettings.LockWaitSeconds, ZarinPalRecoverySettings.LockWaitSecondsDefault),
            Define(PaymentReconciliationSettings.Hour, PaymentReconciliationSettings.HourDefault),
            Define(PaymentReconciliationSettings.CheckPeriodMinutes, PaymentReconciliationSettings.CheckPeriodMinutesDefault),
            Define(PaymentReconciliationSettings.LockWaitSeconds, PaymentReconciliationSettings.LockWaitSecondsDefault),
            Define(PaymentReconciliationSettings.ReportPageSize, PaymentReconciliationSettings.ReportPageSizeDefault),
            Define(PaymentReconciliationSettings.ReportMaxPages, PaymentReconciliationSettings.ReportMaxPagesDefault),
            DefineManualExpiry());
    }

    /// <summary>
    /// Tenant or global. ZarinPal recovery stays global; this setting is the one a tenant can override.
    /// </summary>
    private static SettingDefinition DefineManualExpiry()
    {
        var definition = new SettingDefinition(
            ManualTransferSettings.ExpiryHours,
            ManualTransferSettings.ExpiryHoursDefault,
            isVisibleToClients: false);
        definition.Providers.Add(DefaultValueSettingValueProvider.ProviderName);
        definition.Providers.Add(ConfigurationSettingValueProvider.ProviderName);
        definition.Providers.Add(GlobalSettingValueProvider.ProviderName);
        definition.Providers.Add(TenantSettingValueProvider.ProviderName);
        return definition;
    }

    private static SettingDefinition Define(string name, string defaultValue)
    {
        var definition = new SettingDefinition(name, defaultValue, isVisibleToClients: false);
        definition.Providers.Add(DefaultValueSettingValueProvider.ProviderName);
        definition.Providers.Add(ConfigurationSettingValueProvider.ProviderName);
        definition.Providers.Add(GlobalSettingValueProvider.ProviderName);
        return definition;
    }
}
