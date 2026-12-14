# SufiFinance API

## Application service contracts

- `IAdminExchangeRateAppService`
- `IAdminGatewayConfigAppService`
- `IAdminInvoiceAppService`
- `IAdminPaymentAppService`
- `IAdminWalletAppService`
- `IChartOfAccountsAppService`
- `IDimensionAppService`
- `IExchangeRateAppService`
- `IFinanceSettingsAppService`
- `IFinancialReportingAppService`
- `IFiscalYearAppService`
- `IGeneralLedgerAppService`
- `IInvoiceAppService`
- `IJournalAppService`
- `IJournalEntryAppService`
- `IPaymentAppService`
- `IPaymentCallbackAppService`
- `IPostingRuleAppService`
- `IProviderConfigurationAppService`
- `ISufiFinanceCurrencyAppService`
- `ISufiFinanceCurrencyLookupAppService`
- `IWalletAppService`
- `IZarinPalReconciliationAppService`

## HTTP controllers

- `AccountingController`
- `AdminExchangeRateController`
- `AdminGatewayConfigController`
- `AdminInvoiceController`
- `AdminPaymentController`
- `AdminWalletController`
- `CurrencyConversionIntegrationController`
- `ExchangeRateController`
- `FinancialReportingController`
- `InvoiceController`
- `PaymentCallbackController`
- `PaymentController`
- `PaymentWebhookController`
- `ProviderConfigurationController`
- `WalletController`
- `WalletFundsIntegrationController`
- `WalletQueryIntegrationController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.