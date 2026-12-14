using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Guids;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Testing;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// #582: read-only IInvoiceIntegrationService.GetByExternalReferenceAsync.
/// </summary>
public class InvoiceExternalReferenceLookupTests
{
    private static readonly Guid CustomerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-000000000582");
    private static readonly Guid TenantB = Guid.Parse("b0000000-0000-0000-0000-000000000582");
    private const string ExternalReference = "HelpDesk:Ticket:582";

    [Fact]
    public async Task GetByExternalReferenceAsync_hit_returns_status_paid_amount_and_PaidAt()
    {
        var paidAt = new DateTime(2026, 11, 6, 8, 30, 0, DateTimeKind.Utc);
        var invoice = CreateIssued(TenantA, ExternalReference, unitPrice: 1_000_000m);
        invoice.BeginGatewayPayment(Guid.NewGuid(), Guid.NewGuid(), "Virtual", "pay-582", paidAt);
        invoice.CompleteGatewayPayment(
            invoice.PaymentRequestId!.Value,
            invoice.TotalAmount,
            invoice.CurrencyCode,
            paidAt,
            Guid.NewGuid());

        var repository = Substitute.For<IInvoiceRepository>();
        repository
            .FindByExternalReferenceAsync(ExternalReference, includeDetails: false, Arg.Any<CancellationToken>())
            .Returns(invoice);

        var service = CreateService(repository, TenantA);

        var result = await service.GetByExternalReferenceAsync(ExternalReference);

        result.ShouldNotBeNull();
        result!.InvoiceId.ShouldBe(invoice.Id);
        result.ExternalReference.ShouldBe(ExternalReference);
        result.Status.ShouldBe(InvoiceStatus.Paid);
        result.TotalAmount.ShouldBe(invoice.TotalAmount);
        result.PaidAmount.ShouldBe(invoice.TotalAmount);
        result.PaidAt.ShouldBe(paidAt);
        result.CurrencyCode.ShouldBe("IRR");
    }

    [Fact]
    public async Task GetByExternalReferenceAsync_pending_hit_returns_zero_paid_amount_and_null_PaidAt()
    {
        var invoice = CreateIssued(TenantA, ExternalReference, unitPrice: 500_000m);
        var repository = Substitute.For<IInvoiceRepository>();
        repository
            .FindByExternalReferenceAsync(ExternalReference, includeDetails: false, Arg.Any<CancellationToken>())
            .Returns(invoice);

        var result = await CreateService(repository, TenantA).GetByExternalReferenceAsync(ExternalReference);

        result.ShouldNotBeNull();
        result!.Status.ShouldBe(InvoiceStatus.Pending);
        result.PaidAmount.ShouldBe(0m);
        result.PaidAt.ShouldBeNull();
        result.TotalAmount.ShouldBe(invoice.TotalAmount);
    }

    [Fact]
    public async Task GetByExternalReferenceAsync_missing_returns_none()
    {
        var repository = Substitute.For<IInvoiceRepository>();
        repository
            .FindByExternalReferenceAsync(ExternalReference, includeDetails: false, Arg.Any<CancellationToken>())
            .Returns((Invoice?)null);

        var result = await CreateService(repository, TenantA).GetByExternalReferenceAsync(ExternalReference);

        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetByExternalReferenceAsync_is_read_only_and_does_not_mutate()
    {
        var invoice = CreateIssued(TenantA, ExternalReference, unitPrice: 100_000m);
        var statusBefore = invoice.Status;
        var paidAtBefore = invoice.PaidAt;
        var totalBefore = invoice.TotalAmount;
        var concurrencyBefore = invoice.ConcurrencyStamp;

        var repository = Substitute.For<IInvoiceRepository>();
        repository
            .FindByExternalReferenceAsync(ExternalReference, includeDetails: false, Arg.Any<CancellationToken>())
            .Returns(invoice);

        var service = CreateService(repository, TenantA);
        var result = await service.GetByExternalReferenceAsync(ExternalReference);

        result.ShouldNotBeNull();
        invoice.Status.ShouldBe(statusBefore);
        invoice.PaidAt.ShouldBe(paidAtBefore);
        invoice.TotalAmount.ShouldBe(totalBefore);
        invoice.ConcurrencyStamp.ShouldBe(concurrencyBefore);

        await repository.DidNotReceive()
            .InsertAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await repository.DidNotReceive()
            .UpdateAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await repository.DidNotReceive()
            .DeleteAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    private static Invoice CreateIssued(Guid? tenantId, string externalReference, decimal unitPrice)
    {
        var id = Guid.NewGuid();
        var invoice = new Invoice(
            id,
            tenantId,
            "INV-582",
            CustomerId,
            "IRR",
            "Ticket fee",
            dueDate: null,
            notes: null,
            externalReference: externalReference);
        invoice.ReplaceLines(
        [
            new InvoiceLineItem(Guid.NewGuid(), id, "Ticket fee", 1, unitPrice, 0m, null, null, 0)
        ], vatEnabled: true, vatPercent: 10m);
        invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: true, vatPercent: 10m);
        return invoice;
    }

    private static InvoiceIntegrationService CreateService(
        IInvoiceRepository repository,
        Guid? tenantId)
    {
        var currencies = Substitute.For<ISufiFinanceCurrencyRepository>();
        var distributedLock = Substitute.For<IAbpDistributedLock>();
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns("true");
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns("10");
        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "10"));

        return new InvoiceIntegrationService(
            repository,
            currencies,
            Substitute.For<IGuidGenerator>(),
            distributedLock,
            new InvoiceVatSettingsReader(
                settings,
                definitions,
                NullLogger<InvoiceVatSettingsReader>.Instance))
        {
            LazyServiceProvider = LazyProvider(tenantId)
        };
    }

    private static Volo.Abp.DependencyInjection.AbpLazyServiceProvider LazyProvider(Guid? tenantId)
    {
        var services = new ServiceCollection();
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Id.Returns(tenantId);
        services.AddSingleton(currentTenant);
        services.AddSingleton(Substitute.For<ICurrentUser>());

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        return new Volo.Abp.DependencyInjection.AbpLazyServiceProvider(services.BuildServiceProvider());
    }
}

/// <summary>
/// #582: ABP current-tenant filter on the repository path used by GetByExternalReferenceAsync.
/// </summary>
public class InvoiceExternalReferenceTenantFilterTests
    : AbpIntegratedTest<InvoiceExternalReferenceSqliteTestModule>
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-000000000582");
    private static readonly Guid TenantB = Guid.Parse("b0000000-0000-0000-0000-000000000582");
    private static readonly Guid CustomerId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private const string ExternalReference = "HelpDesk:Ticket:tenant-scope";

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task GetByExternalReferenceAsync_cannot_read_another_tenants_reference()
    {
        var currentTenant = GetRequiredService<ICurrentTenant>();
        var invoices = GetRequiredService<IInvoiceIntegrationService>();
        var repository = GetRequiredService<IInvoiceRepository>();

        using (currentTenant.Change(TenantA))
        {
            var id = Guid.NewGuid();
            var invoice = new Invoice(
                id,
                TenantA,
                "INV-TENANT-A",
                CustomerId,
                "IRR",
                "Scoped ticket",
                dueDate: null,
                notes: null,
                externalReference: ExternalReference);
            invoice.ReplaceLines(
            [
                new InvoiceLineItem(Guid.NewGuid(), id, "Fee", 1, 100_000m, 0m, null, null, 0)
            ], vatEnabled: false, vatPercent: 0m);
            invoice.Issue(Guid.NewGuid(), DateTime.UtcNow, vatEnabled: false, vatPercent: 0m);
            await repository.InsertAsync(invoice, autoSave: true);

            var hit = await invoices.GetByExternalReferenceAsync(ExternalReference);
            hit.ShouldNotBeNull();
            hit!.InvoiceId.ShouldBe(id);
            hit.Status.ShouldBe(InvoiceStatus.Pending);
            hit.PaidAmount.ShouldBe(0m);
            hit.PaidAt.ShouldBeNull();
        }

        using (currentTenant.Change(TenantB))
        {
            (await invoices.GetByExternalReferenceAsync(ExternalReference)).ShouldBeNull();
        }

        using (currentTenant.Change(TenantA))
        {
            (await invoices.GetByExternalReferenceAsync(ExternalReference)).ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task EnsureIssued_from_the_host_is_visible_on_the_owner_customer_list()
    {
        var currentTenant = GetRequiredService<ICurrentTenant>();
        var invoices = GetRequiredService<IInvoiceIntegrationService>();
        var repository = GetRequiredService<IInvoiceRepository>();
        var otherCustomer = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        var due = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

        EnsureIssuedInvoiceResultDto issued;
        using (currentTenant.Change(null))
        {
            issued = await invoices.EnsureIssuedAsync(new EnsureIssuedInvoiceDto
            {
                TenantId = TenantA,
                CustomerUserId = CustomerId,
                CurrencyCode = "IRR",
                Description = "Scale renewal",
                ExternalReference = "SufiSaas:Subscription:visibility",
                DueDate = due,
                LineItems =
                [
                    new CreateInvoiceLineItemDto
                    {
                        Description = "Scale",
                        Quantity = 1,
                        UnitPrice = 29m,
                        TaxRate = 0m
                    }
                ]
            });
        }

        using (currentTenant.Change(TenantA))
        {
            var mine = await repository.GetListAsync(CustomerId, null, null, null, 0, 20, null);
            mine.ShouldContain(invoice => invoice.Id == issued.InvoiceId);
            var someoneElse = await repository.GetListAsync(otherCustomer, null, null, null, 0, 20, null);
            someoneElse.ShouldNotContain(invoice => invoice.Id == issued.InvoiceId);
            var lookup = await invoices.GetByIdAsync(issued.InvoiceId);
            lookup.ShouldNotBeNull();
            lookup!.TenantId.ShouldBe(TenantA);
            lookup.CustomerUserId.ShouldBe(CustomerId);
            lookup.DueDate.ShouldBe(due);
        }

        using (currentTenant.Change(TenantB))
        {
            (await repository.GetListAsync(CustomerId, null, null, null, 0, 20, null))
                .ShouldNotContain(invoice => invoice.Id == issued.InvoiceId);
        }

        using (currentTenant.Change(null))
        {
            (await repository.GetListAsync(CustomerId, null, null, null, 0, 20, null))
                .ShouldNotContain(invoice => invoice.Id == issued.InvoiceId);
        }
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(SufiFinanceInvoicingEntityFrameworkCoreModule),
    typeof(SufiChain.SufiPlatform.Ddd.SufiDddApplicationModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
[AdditionalAssembly(typeof(InvoiceIntegrationService))]
public class InvoiceExternalReferenceSqliteTestModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var lockHandle = Substitute.For<IAbpDistributedLockHandle>();
        var distributedLock = Substitute.For<IAbpDistributedLock>();
        distributedLock
            .TryAcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(lockHandle);
        context.Services.AddSingleton(distributedLock);

        var currencies = Substitute.For<ISufiFinanceCurrencyRepository>();
        currencies.FindByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => new Currency(Guid.NewGuid(), null, ci.ArgAt<string>(0), ci.ArgAt<string>(0), ci.ArgAt<string>(0), 0));
        context.Services.AddSingleton(currencies);

        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns("false");
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns("0");
        context.Services.AddSingleton(settings);

        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "10"));
        context.Services.AddSingleton(definitions);
        context.Services.AddSingleton(NullLogger<InvoiceVatSettingsReader>.Instance);
        context.Services.AddTransient<InvoiceVatSettingsReader>();

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinanceDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinanceInvoicingDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration => configuration.DbContextOptions.UseSqlite(_connection)));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        // Same shared in-memory connection pattern as ZarinPalSandboxTestModule.
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceDbContext>());
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceInvoicingDbContext>());
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _connection.Dispose();
}
