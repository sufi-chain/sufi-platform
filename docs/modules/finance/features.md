# SufiFinance Features

SufiFinance covers payments, wallets, invoicing, and exchange rates, plus the payment provider projects under the same module.

## Implemented surface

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

## Routes

- `/finance/dashboard`
- `/finance/transactions`
- `/panel/admin/finance/accounting/setup`
- `/panel/admin/finance/currencies`
- `/panel/admin/finance/payments/gateways`
- `/panel/admin/finance/payments/virtual`
- `/panel/admin/finance/payments/zarinpal-reconciliation`
- `/panel/finance/accounting`
- `/panel/finance/exchange-rates`
- `/panel/finance/invoices`
- `/panel/finance/invoices/{InvoiceId:guid}/edit`
- `/panel/finance/invoices/{InvoiceId:guid}/print`
- `/panel/finance/invoices/new`
- `/panel/finance/payments`
- `/panel/finance/wallets`
- `/panel/portal/finance/deposit`
- `/panel/portal/finance/exchange-rates`
- `/panel/portal/finance/invoices`
- `/panel/portal/finance/invoices/{InvoiceId:guid}/print`
- `/panel/portal/finance/payment/result`
- `/panel/portal/finance/wallets`

## Feature names

- This module does not declare a dotted feature name in a `*Feature*.cs` file.