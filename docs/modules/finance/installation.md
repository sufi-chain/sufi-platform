# SufiFinance Installation

CLI module id: `finance`.

CLI feature dependencies: users.

## Module classes

Depend on the module class that matches the host layer you are composing:

- `SufiFinanceApplicationContractsModule`
- `SufiFinanceApplicationModule`
- `SufiFinanceBlazorModule`
- `SufiFinanceDomainModule`
- `SufiFinanceDomainSharedModule`
- `SufiFinanceEntityFrameworkCoreModule`
- `SufiFinanceExchangeRatesApplicationContractsModule`
- `SufiFinanceExchangeRatesApplicationModule`
- `SufiFinanceExchangeRatesBlazorModule`
- `SufiFinanceExchangeRatesDomainModule`
- `SufiFinanceExchangeRatesDomainSharedModule`
- `SufiFinanceExchangeRatesEntityFrameworkCoreModule`
- `SufiFinanceExchangeRatesHttpApiClientModule`
- `SufiFinanceExchangeRatesHttpApiModule`
- `SufiFinanceExchangeRatesMongoDBModule`
- `SufiFinanceHttpApiClientModule`
- `SufiFinanceHttpApiModule`
- `SufiFinanceInvoicingApplicationContractsModule`
- `SufiFinanceInvoicingApplicationModule`
- `SufiFinanceInvoicingBlazorModule`
- `SufiFinanceInvoicingDomainModule`
- `SufiFinanceInvoicingDomainSharedModule`
- `SufiFinanceInvoicingEntityFrameworkCoreModule`
- `SufiFinanceInvoicingHttpApiClientModule`
- `SufiFinanceInvoicingHttpApiModule`
- `SufiFinanceInvoicingMongoDBModule`
- `SufiFinanceManualProviderModule`
- `SufiFinanceMongoDBModule`
- `SufiFinancePaymentsApplicationContractsModule`
- `SufiFinancePaymentsApplicationModule`
- `SufiFinancePaymentsBlazorModule`
- `SufiFinancePaymentsDomainModule`
- `SufiFinancePaymentsDomainSharedModule`
- `SufiFinancePaymentsEntityFrameworkCoreModule`
- `SufiFinancePaymentsHttpApiClientModule`
- `SufiFinancePaymentsHttpApiModule`
- `SufiFinancePaymentsMongoDBModule`
- `SufiFinancePaymentTransportBlazorModule`
- `SufiFinancePayPalProviderModule`
- `SufiFinanceShaparakAsanPardakhtProviderModule`
- `SufiFinanceShaparakIdPayProviderModule`
- `SufiFinanceShaparakIranKishProviderModule`
- `SufiFinanceShaparakMellatProviderModule`
- `SufiFinanceShaparakMelliProviderModule`
- `SufiFinanceShaparakParsianProviderModule`
- `SufiFinanceShaparakPasargadProviderModule`
- `SufiFinanceShaparakSamanProviderModule`
- `SufiFinanceShaparakSepehrProviderModule`
- `SufiFinanceShaparakZarinPalProviderModule`
- `SufiFinanceShaparakZibalProviderModule`
- `SufiFinanceStripeProviderModule`
- `SufiFinanceVirtualProviderModule`
- `SufiFinanceWalletsApplicationContractsModule`
- `SufiFinanceWalletsApplicationModule`
- `SufiFinanceWalletsBlazorModule`
- `SufiFinanceWalletsDomainModule`
- `SufiFinanceWalletsDomainSharedModule`
- `SufiFinanceWalletsEntityFrameworkCoreModule`
- `SufiFinanceWalletsHttpApiClientModule`
- `SufiFinanceWalletsHttpApiModule`
- `SufiFinanceWalletsMongoDBModule`

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.