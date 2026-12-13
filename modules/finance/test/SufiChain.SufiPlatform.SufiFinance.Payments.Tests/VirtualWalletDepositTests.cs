using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Virtual;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// A Virtual wallet top-up must credit through the same payment-completed event
/// the other gateways use, whether the success arrives as a callback or an admin confirm.
/// </summary>
public class VirtualWalletDepositTests : AbpIntegratedTest<VirtualWalletDepositTestModule>
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa7");
    private const decimal OpeningBalance = 1_000m;
    private const decimal DepositAmount = 2_500m;

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public VirtualWalletDepositTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinancePaymentsPermissions.Default,
            SufiFinancePaymentsPermissions.Admin,
            SufiFinancePaymentsPermissions.ManageGateways,
            SufiFinanceWalletsPermissions.Default,
            SufiFinanceWalletsPermissions.Admin,
            SufiFinanceWalletsPermissions.ManualCredit);
    }

    [Fact]
    public async Task Return_without_a_decision_stays_open_and_confirm_credits_once()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync("virtual-deposit-return");

        var returned = await CallbackAsync(payment.Id, decision: null);
        returned.Status.ShouldBe(PaymentStatus.Redirected);
        (await ReadWalletAsync()).Balance.ShouldBe(OpeningBalance);

        using (AsUser())
        {
            var admin = GetRequiredService<IAdminPaymentAppService>();
            var confirmed = await admin.DecideVirtualAsync(payment.TrackingNumber, approve: true);
            var repeat = await admin.DecideVirtualAsync(payment.TrackingNumber, approve: true);
            confirmed.Status.ShouldBe(PaymentStatus.Completed);
            repeat.Status.ShouldBe(PaymentStatus.Completed);
        }

        await AssertCreditedOnceAsync(payment.Id);
    }

    [Fact]
    public async Task Confirm_credits_the_wallet_once()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync("virtual-deposit-once");

        PaymentDto confirmed;
        using (AsUser())
        {
            confirmed = await GetRequiredService<IAdminPaymentAppService>()
                .DecideVirtualAsync(payment.TrackingNumber, approve: true);
        }

        confirmed.Status.ShouldBe(PaymentStatus.Completed);
        await AssertCreditedOnceAsync(payment.Id);
    }

    [Fact]
    public async Task Confirming_twice_does_not_credit_the_wallet_twice()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync("virtual-deposit-twice");

        using (AsUser())
        {
            var admin = GetRequiredService<IAdminPaymentAppService>();
            var first = await admin.DecideVirtualAsync(payment.TrackingNumber, approve: true);
            var second = await admin.DecideVirtualAsync(payment.TrackingNumber, approve: true);
            first.Status.ShouldBe(PaymentStatus.Completed);
            second.Status.ShouldBe(PaymentStatus.Completed);
        }

        await AssertCreditedOnceAsync(payment.Id);
    }

    [Fact]
    public async Task Callback_credits_the_wallet_once_and_a_replay_does_not_credit_again()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync("virtual-deposit-callback");

        var completed = await CallbackAsync(payment.Id, VirtualPaymentProvider.ApprovalDecision);
        completed.Status.ShouldBe(PaymentStatus.Completed);
        await AssertCreditedOnceAsync(payment.Id);

        var replay = await CallbackAsync(payment.Id, VirtualPaymentProvider.ApprovalDecision);
        replay.Status.ShouldBe(PaymentStatus.Completed);
        await AssertCreditedOnceAsync(payment.Id);
    }

    private async Task AssertCreditedOnceAsync(Guid paymentId)
    {
        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        wallet.AvailableBalance.ShouldBe(OpeningBalance + DepositAmount);
        var credits = wallet.Entries.Where(entry => entry.SourceId == paymentId.ToString()).ToList();
        credits.Count.ShouldBe(1);
        credits[0].EntryType.ShouldBe(WalletEntryType.Credit);
        credits[0].Amount.ShouldBe(DepositAmount);
        credits[0].SourceType.ShouldBe("Payment");
    }

    private async Task SeedOpeningBalanceAsync()
    {
        using (AsUser())
        {
            await GetRequiredService<IWalletFundsIntegrationService>().CreditAsync(new WalletOperationDto
            {
                OwnerType = "User",
                OwnerId = UserId.ToString(),
                CurrencyCode = "IRR",
                Amount = OpeningBalance,
                IdempotencyKey = "opening-balance",
                SourceType = "Opening",
                SourceId = "seed",
                Description = "Opening balance"
            });
        }
    }

    private async Task<PaymentDto> DepositAsync(string idempotencyKey)
    {
        Guid gatewayId;
        using (AsUser())
        {
            var gateway = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(new SaveGatewayConfigDto
            {
                Name = "Virtual sandbox",
                ProviderKey = VirtualPaymentProvider.ProviderKey,
                IsActive = true,
                TimeoutMinutes = 20,
                SortOrder = 0,
                Environment = GatewayEnvironment.Sandbox,
                SupportedCurrencyCodes = ["IRR"]
            });
            gatewayId = gateway.Id;
        }

        using (AsUser())
        {
            var created = await GetRequiredService<IPaymentAppService>().CreateAsync(new CreatePaymentDto
            {
                Amount = DepositAmount,
                CurrencyCode = "IRR",
                GatewayConfigId = gatewayId,
                IdempotencyKey = idempotencyKey,
                LinkedEntityType = "WalletTopUp",
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
            created.Status.ShouldBe(PaymentStatus.Redirected);
            created.GatewayReference.ShouldNotBeNullOrWhiteSpace();
            return created;
        }
    }

    private async Task<PaymentDto> CallbackAsync(Guid paymentId, string? decision)
    {
        PaymentRequest payment;
        using (GetRequiredService<IDataFilter>().Disable<IMultiTenant>())
        {
            payment = await GetRequiredService<IPaymentRequestRepository>().GetAsync(paymentId);
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["virtualReference"] = payment.GatewayReference!
        };
        if (!string.IsNullOrWhiteSpace(decision))
        {
            values[VirtualPaymentProvider.DecisionParameter] = decision;
        }

        return await GetRequiredService<IPaymentCallbackAppService>().ProcessAsync(
            VirtualPaymentProvider.ProviderKey,
            new PaymentCallbackDto
            {
                CallbackToken = payment.CallbackToken!,
                RequestHost = "console.example",
                Values = values
            });
    }

    private async Task<WalletDto> ReadWalletAsync()
    {
        using (AsUser())
        {
            var list = await GetRequiredService<IWalletAppService>().GetListAsync(new GetWalletsInput
            {
                CurrencyCode = "IRR",
                MaxResultCount = 10
            });
            return await GetRequiredService<IWalletAppService>().GetAsync(list.Items.Single().Id);
        }
    }

    private IDisposable AsUser()
    {
        var tenant = GetRequiredService<ICurrentTenant>().Change(null);
        var user = GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, UserId.ToString())],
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

[DependsOn(typeof(ZarinPalSandboxTestModule), typeof(SufiFinanceVirtualProviderModule))]
public class VirtualWalletDepositTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:EnabledProviders:0"] = VirtualPaymentProvider.ProviderKey,
                ["SufiFinance:Payments:AllowedEnvironments:0"] = nameof(GatewayEnvironment.Sandbox),
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = "https://console.example",
                ["App:SelfUrl"] = "https://console.example"
            })
            .Build();
        context.Services.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));
    }
}
