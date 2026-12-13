using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.Manual;
using Volo.Abp;
using Volo.Abp.Autofac;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// Admin confirm of a Manual bank-transfer wallet deposit must credit through the
/// same <see cref="ETOs.PaymentCompletedEto"/> path the online gateways use.
/// </summary>
public class ManualWalletDepositTests : SufiChain.SufiPlatform.SufiFinance.Payments.Tests.AbpIntegratedManualWalletTest
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6");
    private const decimal OpeningBalance = 1_000m;
    private const decimal DepositAmount = 2_500m;

    public ManualWalletDepositTests()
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
    public async Task Confirm_credits_the_wallet_once_and_writes_one_ledger_entry()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync(DepositAmount, "manual-deposit-1", "TRX-696");

        PaymentDto confirmed;
        using (AsUser())
        {
            confirmed = await GetRequiredService<IAdminPaymentAppService>().DecideManualAsync(payment.Id, approve: true);
        }

        confirmed.Status.ShouldBe(PaymentStatus.Completed);
        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        wallet.AvailableBalance.ShouldBe(OpeningBalance + DepositAmount);
        var credit = wallet.Entries.Single(entry => entry.SourceId == payment.Id.ToString());
        credit.EntryType.ShouldBe(WalletEntryType.Credit);
        credit.Amount.ShouldBe(DepositAmount);
        credit.SourceType.ShouldBe("Payment");
    }

    [Fact]
    public async Task Confirming_twice_does_not_credit_the_wallet_twice()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync(DepositAmount, "manual-deposit-twice", "TRX-696-TWICE");

        using (AsUser())
        {
            var first = await GetRequiredService<IAdminPaymentAppService>().DecideManualAsync(payment.Id, approve: true);
            var second = await GetRequiredService<IAdminPaymentAppService>().DecideManualAsync(payment.Id, approve: true);
            first.Status.ShouldBe(PaymentStatus.Completed);
            second.Status.ShouldBe(PaymentStatus.Completed);
        }

        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        wallet.Entries.Count(entry => entry.SourceId == payment.Id.ToString()).ShouldBe(1);
    }

    [Fact]
    public async Task Reject_fails_the_payment_and_does_not_credit_the_wallet()
    {
        await SeedOpeningBalanceAsync();
        var payment = await DepositAsync(DepositAmount, "manual-deposit-reject", "TRX-696-REJECT");

        using (AsUser())
        {
            var rejected = await GetRequiredService<IAdminPaymentAppService>().DecideManualAsync(payment.Id, approve: false);
            rejected.Status.ShouldBe(PaymentStatus.Failed);
            var again = await GetRequiredService<IAdminPaymentAppService>().DecideManualAsync(payment.Id, approve: false);
            again.Status.ShouldBe(PaymentStatus.Failed);
        }

        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance);
        wallet.Entries.ShouldNotContain(entry => entry.SourceId == payment.Id.ToString());
    }

    /// <summary>
    /// The inbox unit of work runs every <see cref="PaymentCompletedEto"/> handler and rolls
    /// them back together when one throws. Accounting does that when no posting rule is
    /// configured. The credit has to commit on its own, and a second delivery must not
    /// credit again.
    /// </summary>
    [Fact]
    public async Task Credit_commits_when_the_inbox_unit_of_work_rolls_back_and_a_retry_does_not_credit_again()
    {
        await SeedOpeningBalanceAsync();
        var paymentId = Guid.NewGuid();
        var eto = new PaymentCompletedEto
        {
            Id = Guid.NewGuid(),
            OccurredAt = new DateTime(2026, 10, 31, 23, 2, 0, DateTimeKind.Utc),
            PaymentRequestId = paymentId,
            TrackingNumber = 6,
            Amount = DepositAmount,
            CurrencyCode = "IRR",
            ProviderKey = ManualPaymentProviderConsts.ProviderKey,
            GatewayReference = "manual-ref",
            LinkedEntityType = "WalletTopUp",
            PayerUserId = UserId
        };

        using (AsUser())
        {
            using var inbox = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
            await GetRequiredService<PaymentCompletedWalletEventHandler>().HandleEventAsync(eto);
        }

        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        wallet.Entries.Count(entry => entry.SourceId == paymentId.ToString()).ShouldBe(1);

        using (AsUser())
        {
            await GetRequiredService<PaymentCompletedWalletEventHandler>().HandleEventAsync(eto);
        }

        wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        wallet.Entries.Count(entry => entry.SourceId == paymentId.ToString()).ShouldBe(1);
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

    private async Task<PaymentDto> DepositAsync(decimal amount, string idempotencyKey, string transferReference)
    {
        Guid gatewayId;
        using (AsUser())
        {
            var gateway = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(new SaveGatewayConfigDto
            {
                Name = "Bank transfer",
                ProviderKey = ManualPaymentProviderConsts.ProviderKey,
                IsActive = true,
                TimeoutMinutes = 20,
                SortOrder = 0,
                Environment = GatewayEnvironment.Sandbox,
                SupportedCurrencyCodes = ["IRR"],
                Parameters = new Dictionary<string, string?>
                {
                    [ManualPaymentProviderConsts.BankNameParameter] = "Example Bank",
                    [ManualPaymentProviderConsts.AccountHolderParameter] = "Sufi Labs",
                    [ManualPaymentProviderConsts.IbanParameter] = "IR120000000000000000000001",
                    [ManualPaymentProviderConsts.InstructionsParameter] = "Use the tracking number as the transfer description."
                }
            });
            gatewayId = gateway.Id;
        }

        PaymentDto created;
        using (AsUser())
        {
            created = await GetRequiredService<IPaymentAppService>().CreateAsync(new CreatePaymentDto
            {
                Amount = amount,
                CurrencyCode = "IRR",
                GatewayConfigId = gatewayId,
                IdempotencyKey = idempotencyKey,
                LinkedEntityType = "WalletTopUp",
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
            created.Status.ShouldBe(PaymentStatus.PendingManual);
            await GetRequiredService<IPaymentAppService>().SubmitManualTransferAsync(created.Id, new SubmitManualTransferDto
            {
                TransferReference = transferReference
            });
        }

        return created;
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

[DependsOn(typeof(ZarinPalSandboxTestModule), typeof(SufiFinanceManualProviderModule))]
public class ManualWalletDepositTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:EnabledProviders:0"] = ManualPaymentProviderConsts.ProviderKey,
                ["SufiFinance:Payments:AllowedEnvironments:0"] = nameof(GatewayEnvironment.Sandbox),
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = "https://console.example",
                ["App:SelfUrl"] = "https://console.example"
            })
            .Build();
        context.Services.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));
    }
}

/// <summary>
/// Named wrapper so the test class can stay a normal xUnit class while the module
/// generic stays on a type the fixture owns.
/// </summary>
public abstract class AbpIntegratedManualWalletTest : Volo.Abp.Testing.AbpIntegratedTest<ManualWalletDepositTestModule>
{
    protected override void SetAbpApplicationCreationOptions(Volo.Abp.AbpApplicationCreationOptions options) =>
        options.UseAutofac();
}
