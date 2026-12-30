using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Tests;

public class FinanceReleaseReviewTests
{
    [Fact]
    public void Soft_delete_unique_indexes_filter_IsDeleted()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore/EntityFrameworkCore/SufiFinanceDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueForActiveRows(builder)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore/EntityFrameworkCore/SufiFinancePaymentsDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"GatewayReference\"), SufiIndexRule.ActiveRows)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore/EntityFrameworkCore/SufiFinanceWalletsDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueForActiveRows(builder)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore/EntityFrameworkCore/SufiFinanceInvoicingDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"ExternalReference\"), SufiIndexRule.ActiveRows)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore/EntityFrameworkCore/SufiFinanceExchangeRatesDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueForActiveRows(builder)");
    }

    [Fact]
    public void Mongo_unique_indexes_ignore_soft_deleted_rows()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.MongoDB/MongoDB/SufiFinanceMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB/MongoDB/SufiFinancePaymentsMongoDbContextExtensions.cs"))
            .ShouldContain("CreateUniqueSoftDeleteIndex");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Wallets.MongoDB/MongoDB/SufiFinanceWalletsMongoDbContextExtensions.cs"))
            .ShouldContain("CreateUniqueSoftDeleteIndex");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Invoicing.MongoDB/MongoDB/SufiFinanceInvoicingMongoDbContextExtensions.cs"))
            .ShouldContain("CreateUniqueSoftDeleteIndex");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB/MongoDB/SufiFinanceExchangeRatesMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    [Fact]
    public void Solution_lists_only_existing_Finance_projects()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.SufiFinance.slnx", "modules/finance"));
        slnx.ShouldNotContain("SufiFinance.DemoHost");
        slnx.ShouldNotContain("Directory.Build.props");
        slnx.ShouldContain("SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.csproj");
        slnx.ShouldContain("../../test/finance/SufiChain.SufiPlatform.SufiFinance.Domain.Tests");
    }

    [Fact]
    public void Posting_rule_list_uses_async_executer()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.Application/Accounting/AccountingApplicationServices.cs"));
        source.ShouldContain("await AsyncExecuter.LongCountAsync(query)");
        source.ShouldContain("await AsyncExecuter.ToListAsync(query");
        source.ShouldNotContain("var total = query.LongCount();");
    }

    [Fact]
    public void Exchange_rate_list_filters_freshness_before_paging()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Application/ExchangeRates/ExchangeRateApplicationServices.cs"));
        source.ShouldContain("input.IsFresh, now");
        source.ShouldNotContain("items.Where(rate => rate.IsUsable(_clock.Now) == input.IsFresh)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore/Rates/EfCoreExchangeRateRepositories.cs"))
            .ShouldContain("rate.ExpiresAt > freshnessAt");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.MongoDB/Rates/MongoExchangeRateRepositories.cs"))
            .ShouldContain("rate.ExpiresAt > freshnessAt");
    }

    [Fact]
    public void Portal_payment_reads_require_the_current_payer()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.Payments.Application/Payments/PaymentAppServices.cs"));
        source.ShouldContain("EnsureOwned(payment);");
        source.ShouldContain("EnsureOwned(existing);");
    }

    [Fact]
    public void Host_finance_workers_and_webhooks_scan_every_tenant()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore/Payments/EfCorePaymentRequestRepository.cs"))
            .ShouldContain("FindByGatewayReferenceAsync");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore/Payments/EfCorePaymentRequestRepository.cs"))
            .ShouldContain("DataFilter.Disable<IMultiTenant>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.MongoDB/Payments/MongoPaymentRequestRepository.cs"))
            .ShouldContain("DataFilter.Disable<IMultiTenant>()");
        var webhook = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.Payments.Application/Payments/PaymentAppServices.cs"));
        webhook.ShouldContain("DataFilter.Disable<IMultiTenant>()");
        webhook.ShouldContain("CurrentTenant.Change(payment.TenantId)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.Application/Workers/ZarinPalRecoveryWorkers.cs"))
            .ShouldContain("Disable<IMultiTenant>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Invoicing.Application/Workers/InvoiceExpiryWorker.cs"))
            .ShouldContain("Disable<IMultiTenant>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Wallets.Application/Workers/ReservationExpiryWorker.cs"))
            .ShouldContain("Disable<IMultiTenant>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Application/ExchangeRates/ExchangeRateApplicationServices.cs"))
            .ShouldContain("_dataFilter.Disable<IMultiTenant>()");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.Application/Payments/ManualTransferExpiry.cs"))
            .ShouldContain("_currentTenant.Change(payment.TenantId)");
    }

    [Fact]
    public void Wallet_query_http_requires_auth_and_hides_other_owners()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Wallets.HttpApi/Controllers/WalletController.cs"))
            .ShouldContain("[Authorize]");
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.Wallets.Application/Wallets/WalletApplicationServices.cs"));
        source.ShouldContain("SufiFinanceWalletsPermissions.Admin");
        source.ShouldContain("ownerId != CurrentUser.Id?.ToString()");
    }

    [Fact]
    public void Duplicate_exchange_provider_key_reports_already_exists()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Application/ExchangeRates/ExchangeRateApplicationServices.cs"));
        source.ShouldContain("SufiFinanceExchangeRatesErrorCodes.ProviderKeyAlreadyExists");
        source.ShouldNotContain("throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.ProviderNotFound);");
        typeof(SufiFinanceExchangeRatesErrorCodes)
            .GetField(nameof(SufiFinanceExchangeRatesErrorCodes.ProviderKeyAlreadyExists))
            .ShouldNotBeNull();
    }

    [Fact]
    public void AsanPardakht_request_timestamp_uses_a_24_hour_clock()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.AsanPardakht/AsanPardakhtPaymentProvider.cs"));
        source.ShouldContain("yyyyMMdd HHmmss");
        source.ShouldNotContain("yyyyMMdd hhmmss", Case.Sensitive);
    }

    [Fact]
    public void Bounded_context_error_namespaces_are_mapped()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Payments.Domain.Shared/SufiFinancePaymentsDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(SufiFinancePaymentsErrorCodes.Namespace");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Wallets.Domain.Shared/SufiFinanceWalletsDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(SufiFinanceWalletsErrorCodes.Namespace");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.Invoicing.Domain.Shared/SufiFinanceInvoicingDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(SufiFinanceInvoicingErrorCodes.Namespace");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Domain.Shared/SufiFinanceExchangeRatesDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(SufiFinanceExchangeRatesErrorCodes.Namespace");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Every_bounded_context_error_code_has_a_localization_entry(string culture)
    {
        var path = Find(
            $"SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance/{culture}.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        texts.TryGetProperty("SufiFinance:CurrencyNotFound", out var currencyNotFound).ShouldBeTrue($"{culture} misses SufiFinance:CurrencyNotFound");
        currencyNotFound.GetString().ShouldNotBeNullOrWhiteSpace();

        foreach (var type in new[]
        {
            typeof(SufiFinancePaymentsErrorCodes),
            typeof(SufiFinanceWalletsErrorCodes),
            typeof(SufiFinanceInvoicingErrorCodes),
            typeof(SufiFinanceExchangeRatesErrorCodes)
        })
        {
            var codes = type
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.FieldType == typeof(string) && field.Name != "Namespace")
                .Select(field => (string)field.GetValue(null)!);

            foreach (var code in codes)
            {
                texts.TryGetProperty(code, out var text).ShouldBeTrue($"{culture} misses {code}");
                text.GetString().ShouldNotBeNullOrWhiteSpace();
            }
        }
    }

    [Theory]
    [InlineData("en", "Reconcile payments")]
    [InlineData("fa", "تطبیق پرداخت‌ها")]
    [InlineData("ar", "مطابقة المدفوعات")]
    [InlineData("es", "Conciliar pagos")]
    public void Reconcile_permission_names_the_payment_service(string culture, string expected)
    {
        var path = Find(
            $"SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance/{culture}.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        texts.TryGetProperty("Permission:SufiFinance.Payments.Reconcile", out var text).ShouldBeTrue();
        text.GetString().ShouldBe(expected);
        text.GetString()!.Contains("ZarinPal", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
    }

    [Fact]
    public void Spanish_finance_ui_uses_accounting_and_rate_terms()
    {
        var path = Find(
            "SufiChain.SufiPlatform.SufiFinance.Domain.Shared/Localization/SufiFinance/es.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var texts = document.RootElement.GetProperty("texts");
        texts.GetProperty("Accounting:Journals").GetString().ShouldBe("Diarios");
        texts.GetProperty("AccountType:Liability").GetString().ShouldBe("Pasivo");
        texts.GetProperty("ExchangeRates:Rate").GetString().ShouldBe("Tipo");
        texts.GetProperty("ExchangeRates:Stale").GetString().ShouldBe("Caducado");
        texts.GetProperty("GatewayEnvironment:Sandbox").GetString().ShouldBe("Pruebas");
        texts.GetProperty("InvoicePaymentMethod:Gateway").GetString().ShouldBe("Pasarela");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.SufiFinance.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Payments.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Wallets.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.Invoicing.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Domain/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    private static string Find(string relative, string anchor = "modules/finance/src")
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, anchor, relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
