using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiFinance.Accounting;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore.Eventing;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.Manual;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Permissions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class MissingAccountingPostingRuleTests : AbpIntegratedManualWalletAccountingTest
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6");
    private const decimal OpeningBalance = 1_000m;
    private const decimal DepositAmount = 2_500m;

    public MissingAccountingPostingRuleTests()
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
    public async Task Missing_posting_rule_credits_once_marks_posting_pending_and_does_not_retry()
    {
        await SeedOpeningBalanceAsync();
        var paymentId = Guid.NewGuid();
        var eto = ManualDepositCompleted(paymentId, Guid.NewGuid());

        using (AsUser())
        {
            await GetRequiredService<PaymentCompletedWalletEventHandler>().HandleEventAsync(eto);
            await GetRequiredService<PaymentCompletedAccountingEventHandler>().HandleEventAsync(eto);
        }

        var wallet = await ReadWalletAsync();
        wallet.Balance.ShouldBe(OpeningBalance + DepositAmount);
        var credit = wallet.Entries.Single(entry => entry.SourceId == paymentId.ToString());
        credit.Amount.ShouldBe(DepositAmount);
        credit.PostingStatus.ShouldBe(WalletLedgerPostingStatus.PostingPending);
        wallet.Entries.Single(entry => entry.SourceId == "seed").PostingStatus.ShouldBe(WalletLedgerPostingStatus.NotRequired);

        using (AsUser())
        {
            using var lookup = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
            var stored = await GetRequiredService<IWalletRepository>().FindByIdempotencyKeyAsync($"payment:{paymentId}:complete");
            stored.ShouldNotBeNull();
            stored.Entries.Single(entry => entry.SourceId == paymentId.ToString()).IdempotencyKey
                .ShouldBe($"payment:{paymentId}:complete");
            await lookup.CompleteAsync();
        }

        var receipt = await FindPaymentReceiptAsync();
        receipt.Status.ShouldBe(EventProcessingStatus.Processed);
        receipt.NextAttemptAt.ShouldBeNull();
        GetRequiredService<RecordingLoggerProvider>().Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Warning &&
            entry.Message.Contains(AccountingPostingRuleKeys.PaymentCompleted, StringComparison.Ordinal) &&
            entry.Message.Contains("posting-pending", StringComparison.Ordinal));

        using (AsUser())
        {
            await GetRequiredService<PaymentCompletedAccountingEventHandler>().HandleEventAsync(eto);
        }

        (await FindPaymentReceiptAsync()).Status.ShouldBe(EventProcessingStatus.Processed);
        (await ReadWalletAsync()).Balance.ShouldBe(OpeningBalance + DepositAmount);
        (await ReadWalletAsync()).Entries.Count(entry => entry.SourceId == paymentId.ToString()).ShouldBe(1);
    }

    private static PaymentCompletedEto ManualDepositCompleted(Guid paymentId, Guid eventId) => new()
    {
        Id = eventId,
        OccurredAt = new DateTime(2026, 10, 31, 23, 2, 0, DateTimeKind.Utc),
        PaymentRequestId = paymentId,
        TrackingNumber = 6,
        Amount = DepositAmount,
        CurrencyCode = "IRR",
        ProviderKey = ManualPaymentProviderConsts.ProviderKey,
        LinkedEntityType = "WalletTopUp",
        PayerUserId = UserId
    };

    [Fact]
    public async Task Genuine_accounting_failure_still_fails_the_inbox_event()
    {
        var paymentId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        using (AsUser())
        {
            using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
            {
                await GetRequiredService<IPostingRuleRepository>().InsertAsync(new PostingRule(
                    Guid.NewGuid(),
                    tenantId: null,
                    AccountingPostingRuleKeys.PaymentCompleted,
                    sourceType: "NotAPayment",
                    name: "Mismatched payment rule",
                    journalId: Guid.NewGuid(),
                    lines:
                    [
                        new PostingRuleLine(Guid.NewGuid(), PostingRuleSide.Debit),
                        new PostingRuleLine(Guid.NewGuid(), PostingRuleSide.Credit)
                    ]), autoSave: true);
                await uow.CompleteAsync();
            }

            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<PaymentCompletedAccountingEventHandler>().HandleEventAsync(new PaymentCompletedEto
                {
                    Id = eventId,
                    OccurredAt = new DateTime(2026, 10, 31, 23, 2, 0, DateTimeKind.Utc),
                    PaymentRequestId = paymentId,
                    Amount = DepositAmount,
                    CurrencyCode = "IRR",
                    LinkedEntityType = "WalletTopUp",
                    PayerUserId = UserId
                }));
            exception.Code.ShouldBe(SufiFinanceErrorCodes.AccountingPostingRuleInvalid);
        }

        var receipt = await FindReceiptAsync(eventId);
        receipt.Status.ShouldBe(EventProcessingStatus.RetryScheduled);
        receipt.NextAttemptAt.ShouldNotBeNull();
    }

    private async Task<EventInboxReceiptRecord> FindPaymentReceiptAsync()
    {
        var receipts = await ListReceiptsAsync();
        return receipts.Single(receipt => receipt.Consumer == nameof(PaymentCompletedAccountingEventHandler));
    }

    private async Task<EventInboxReceiptRecord> FindReceiptAsync(Guid eventId)
    {
        var receipts = await ListReceiptsAsync();
        return receipts.Single(receipt => receipt.EventId == eventId);
    }

    private async Task<List<EventInboxReceiptRecord>> ListReceiptsAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var db = await GetRequiredService<IDbContextProvider<ISufiFinanceDbContext>>().GetDbContextAsync();
        return await db.EventInboxReceipts.ToListAsync();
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

[DependsOn(
    typeof(ManualWalletDepositTestModule),
    typeof(SufiFinanceEntityFrameworkCoreModule))]
[AdditionalAssembly(typeof(PaymentCompletedAccountingEventHandler))]
public class ManualWalletAccountingTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IAccountingPostingRuleLookup, AccountingPostingRuleLookup>());
        context.Services.AddSingleton<RecordingLoggerProvider>();
        context.Services.AddSingleton<ILoggerProvider>(serviceProvider => serviceProvider.GetRequiredService<RecordingLoggerProvider>());
        Configure<AbpUnitOfWorkDefaultOptions>(options =>
        {
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Disabled;
        });
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings[SufiFinanceDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceDbContext>());
    }
}

public abstract class AbpIntegratedManualWalletAccountingTest : Volo.Abp.Testing.AbpIntegratedTest<ManualWalletAccountingTestModule>
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();
}

public sealed class RecordingLoggerProvider : ILoggerProvider
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public ILogger CreateLogger(string categoryName) => new RecordingLogger(Entries);

    public void Dispose()
    {
    }

    private sealed class RecordingLogger(List<(LogLevel Level, string Message)> entries) : ILogger
    {
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (entries)
            {
                entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
        }
    }
}
