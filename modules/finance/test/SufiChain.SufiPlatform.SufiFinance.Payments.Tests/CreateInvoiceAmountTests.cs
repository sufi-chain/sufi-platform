using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class CreateInvoiceAmountTests
{
    [Fact]
    public async Task CreateInvoice_UnitPrice10000_Stored10000()
    {
        Invoice? stored = null;
        var repository = Substitute.For<IInvoiceRepository>();
        repository.InsertAsync(Arg.Any<Invoice>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<Invoice>();
                return stored;
            });

        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns("false");
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns("0");
        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "0"));

        var service = new AdminInvoiceAppService(
            repository,
            SimpleGuidGenerator.Instance,
            new InvoiceVatSettingsReader(settings, definitions, NullLogger<InvoiceVatSettingsReader>.Instance))
        {
            LazyServiceProvider = LazyProvider()
        };

        var created = await service.CreateAsync(new CreateInvoiceDto
        {
            CustomerUserId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            CurrencyCode = "IRR",
            Description = "Deposit evidence",
            LineItems =
            [
                new CreateInvoiceLineItemDto
                {
                    Description = "Line",
                    Quantity = 1,
                    UnitPrice = 10_000m
                }
            ]
        });

        stored.ShouldNotBeNull();
        stored!.LineItems.Single().UnitPrice.ShouldBe(10_000m);
        created.LineItems.Single().UnitPrice.ShouldBe(10_000m);
    }

    private static AbpLazyServiceProvider LazyProvider()
    {
        var services = new ServiceCollection();
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        services.AddSingleton(tenant);
        services.AddSingleton(Substitute.For<ICurrentUser>());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }
}
