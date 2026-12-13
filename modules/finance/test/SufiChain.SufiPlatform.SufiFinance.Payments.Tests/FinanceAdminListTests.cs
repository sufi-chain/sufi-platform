using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>FIN-30: admin lists resolve user names in one lookup.</summary>
public class FinanceAdminListTests
{
    [Fact]
    public async Task AdminInvoiceList_ReturnsCustomerName_SingleLookup()
    {
        var customerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
        var customerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
        var invoices = new List<Invoice>
        {
            new(Guid.NewGuid(), null, "INV-A", customerA, "IRR", "A", null, null, null),
            new(Guid.NewGuid(), null, "INV-B", customerB, "IRR", "B", null, null, null)
        };
        var repository = Substitute.For<IInvoiceRepository>();
        repository.GetListAsync(Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<InvoiceStatus?>(), Arg.Any<string?>(),
                Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(invoices);
        repository.GetCountAsync(Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<InvoiceStatus?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(2);

        var users = Substitute.For<IIdentityUserRepository>();
        var userA = new IdentityUser(customerA, "ada", "ada@example.com") { Name = "Ada", Surname = "Lovelace" };
        var userB = new IdentityUser(customerB, "alan", "alan@example.com");
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([userA, userB]);

        var service = new AdminInvoiceAppService(repository, SimpleGuidGenerator.Instance, VatReader())
        {
            LazyServiceProvider = Provider(users)
        };

        var page = await service.GetListAsync(new GetInvoicesInput { MaxResultCount = 20 });

        page.Items.Select(item => item.CustomerDisplayName).ShouldBe(["Ada Lovelace", "alan"]);
        await users.Received(1).GetListByIdsAsync(
            Arg.Is<IEnumerable<Guid>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { customerA, customerB }.OrderBy(id => id))),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AdminWallets_UserOwner_ShowsName()
    {
        var owner = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
        var wallet = new Wallet(Guid.NewGuid(), null, "User", owner.ToString(), "IRR", Guid.NewGuid(), DateTime.UtcNow);
        var repository = Substitute.For<IWalletRepository>();
        repository.GetListAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<WalletStatus?>(),
                Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns([wallet]);
        repository.GetCountAsync(Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<WalletStatus?>(), Arg.Any<CancellationToken>())
            .Returns(1);
        var users = Substitute.For<IIdentityUserRepository>();
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([new IdentityUser(owner, "grace", "grace@example.com") { Name = "Grace" }]);

        var service = new AdminWalletAppService(repository, SimpleGuidGenerator.Instance)
        {
            LazyServiceProvider = Provider(users)
        };

        var page = await service.GetListAsync(new GetWalletsInput { MaxResultCount = 20 });

        page.Items.Single().OwnerDisplayName.ShouldBe("Grace");
        page.Items.Single().OwnerId.ShouldBe(owner.ToString());
        await users.Received(1).GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    private static InvoiceVatSettingsReader VatReader()
    {
        var settings = Substitute.For<Volo.Abp.Settings.ISettingProvider>();
        var definitions = Substitute.For<Volo.Abp.Settings.ISettingDefinitionManager>();
        return new InvoiceVatSettingsReader(settings, definitions, Microsoft.Extensions.Logging.Abstractions.NullLogger<InvoiceVatSettingsReader>.Instance);
    }

    private static AbpLazyServiceProvider Provider(IIdentityUserRepository users)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<ICurrentTenant>());
        services.AddSingleton(Substitute.For<ICurrentUser>());
        services.AddSingleton(Substitute.For<IClock>());
        services.AddSingleton(users);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        return new AbpLazyServiceProvider(services.BuildServiceProvider());
    }
}
