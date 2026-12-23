using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// FIN-39: the default user role can see only its own invoices, and a wallet get hides another owner.
/// </summary>
public class PortalFinanceAccessTests : AbpIntegratedTest<ZarinPalSandboxTestModule>
{
    private static readonly Guid OwnerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid OtherId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public PortalFinanceAccessTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinanceInvoicingPermissions.Default,
            SufiFinanceInvoicingPermissions.Admin,
            SufiFinanceInvoicingPermissions.Create,
            SufiFinanceInvoicingPermissions.ManageLifecycle,
            SufiFinancePaymentsPermissions.Default,
            SufiFinanceWalletsPermissions.Default);
    }

    [Fact]
    public async Task PortalInvoices_UserRole_ListsOwnInvoicesOnly()
    {
        var invoice = await IssueForAsync(OwnerId);
        await IssueForAsync(OtherId);

        using (As(OwnerId))
        {
            var listed = await GetRequiredService<IInvoiceAppService>().GetListAsync(new GetInvoicesInput { MaxResultCount = 20 });
            listed.Items.Select(item => item.Id).ShouldBe([invoice.Id]);
        }
    }

    [Fact]
    public async Task PortalInvoices_OtherUsersInvoice_NotFound()
    {
        var invoice = await IssueForAsync(OwnerId);
        using (As(OtherId))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                GetRequiredService<IInvoiceAppService>().GetAsync(invoice.Id));
        }
    }

    [Fact]
    public async Task PortalPayments_OtherUsersPayment_NotFound()
    {
        var payment = await InsertPaymentAsync(OwnerId);
        using (As(OtherId))
        {
            var payments = GetRequiredService<IPaymentAppService>();
            await Should.ThrowAsync<EntityNotFoundException>(() => payments.GetAsync(payment.Id));
            await Should.ThrowAsync<EntityNotFoundException>(() =>
                payments.GetByTrackingNumberAsync(payment.TrackingNumber));
        }
    }

    [Fact]
    public async Task PortalPayments_Owner_CanReadOwnPayment()
    {
        var payment = await InsertPaymentAsync(OwnerId);
        using (As(OwnerId))
        {
            var payments = GetRequiredService<IPaymentAppService>();
            (await payments.GetAsync(payment.Id)).Id.ShouldBe(payment.Id);
            (await payments.GetByTrackingNumberAsync(payment.TrackingNumber)).Id.ShouldBe(payment.Id);
        }
    }

    [Fact]
    public async Task WalletQuery_OtherOwner_ReturnsNull()
    {
        var wallet = new Wallet(Guid.NewGuid(), null, "User", OwnerId.ToString(), "IRR", Guid.NewGuid(), DateTime.UtcNow);
        await GetRequiredService<IWalletRepository>().InsertAsync(wallet, autoSave: true);

        using (As(OtherId))
        {
            (await GetRequiredService<IWalletQueryIntegrationService>()
                .FindAsync("User", OwnerId.ToString(), "IRR")).ShouldBeNull();
        }

        using (As(OwnerId))
        {
            (await GetRequiredService<IWalletQueryIntegrationService>()
                .FindAsync("User", OwnerId.ToString(), "IRR"))!.Id.ShouldBe(wallet.Id);
        }
    }

    [Fact]
    public async Task WalletPortal_OtherOwner_NotFound()
    {
        var walletId = Guid.NewGuid();
        var wallet = new Wallet(walletId, null, "User", OwnerId.ToString(), "IRR", Guid.NewGuid(), DateTime.UtcNow);
        var repository = Substitute.For<IWalletRepository>();
        repository.GetAsync(walletId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(wallet);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(OtherId);
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<ICurrentTenant>());
        services.AddSingleton(currentUser);
        services.AddSingleton(Substitute.For<IClock>());
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        var service = new WalletAppService(repository)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };

        await Should.ThrowAsync<EntityNotFoundException>(() => service.GetAsync(walletId));
    }

    private async Task<InvoiceDto> IssueForAsync(Guid customerId)
    {
        using (As(OwnerId))
        {
            var admin = GetRequiredService<IAdminInvoiceAppService>();
            var created = await admin.CreateAsync(new CreateInvoiceDto
            {
                CustomerUserId = customerId,
                CurrencyCode = "IRR",
                Description = "Portal " + customerId.ToString("N")[..8],
                LineItems = [new CreateInvoiceLineItemDto { Description = "Line", Quantity = 1, UnitPrice = 1000 }]
            });
            return await admin.IssueAsync(created.Id);
        }
    }

    private async Task<PaymentRequest> InsertPaymentAsync(Guid payerUserId)
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            null,
            payerUserId,
            Random.Shared.NextInt64(1, long.MaxValue),
            1000m,
            "IRR",
            Guid.NewGuid(),
            "Shaparak.ZarinPal",
            Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")[..16],
            "https://console.example",
            DateTime.UtcNow.AddMinutes(20),
            "portal-" + payerUserId.ToString("N"));
        await GetRequiredService<IPaymentRequestRepository>().InsertAsync(payment, autoSave: true);
        return payment;
    }

    private IDisposable As(Guid userId)
    {
        var tenant = GetRequiredService<ICurrentTenant>().Change(null);
        var user = GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, userId.ToString())],
            authenticationType: "Test")));
        return new Scope(tenant, user);
    }

    private sealed class Scope(IDisposable tenant, IDisposable user) : IDisposable
    {
        public void Dispose()
        {
            user.Dispose();
            tenant.Dispose();
        }
    }
}
