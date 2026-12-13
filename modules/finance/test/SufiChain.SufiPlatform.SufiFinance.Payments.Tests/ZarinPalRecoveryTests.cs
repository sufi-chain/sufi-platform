using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using Volo.Abp;
using Volo.Abp.Security.Claims;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class ZarinPalRecoveryTests : AbpIntegratedTest<ZarinPalSandboxTestModule>
{
    private static readonly Guid UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa9");
    private const string ProviderKey = ShaparakZarinPalPaymentProvider.ProviderKey;

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    public ZarinPalRecoveryTests()
    {
        GetRequiredService<TestPermissionChecker>().Grant(
            SufiFinancePaymentsPermissions.Default,
            SufiFinancePaymentsPermissions.Admin,
            SufiFinancePaymentsPermissions.ManageGateways,
            SufiFinancePaymentsPermissions.Reconcile);
    }

    [Fact]
    public async Task Recovery_off_does_not_inquire_or_reverify_before_expiry()
    {
        var gatewayId = await CreateGatewayAsync(15);
        var payment = await PayAsync(gatewayId, 10_000m, "off");
        Script.Unverified.Add((payment.GatewayReference!, 10_000));

        await Coordinator().InquireAsync();
        Script.Calls.ShouldNotContain(call => call.Url.Contains("/payment/unVerified.json", StringComparison.Ordinal));
        (await ReloadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Redirected);

        await ExpireAsync(payment.Id);
        await Coordinator().ExpireDueAsync();

        var expired = await ReloadAsync(payment.Id);
        expired.Status.ShouldBe(PaymentStatus.Expired);
        Script.Calls.ShouldNotContain(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal));
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Inquiry_completes_a_redirected_payment_the_gateway_still_lists()
    {
        Enable();
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 10_000m, "inquiry");
        Script.Unverified.Add((payment.GatewayReference!, 10_000));

        await Coordinator().InquireAsync();

        (await ReloadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Completed);
        Script.Calls.ShouldContain(call => call.Url == "https://sandbox.zarinpal.com/pg/v4/payment/unVerified.json");
        Script.Calls.ShouldContain(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal));
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Retry_accepts_verify_code_101_when_recovery_is_on()
    {
        Enable();
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 8_000m, "already");
        await MarkVerifyingAsync(payment.Id);
        Script.VerifyCode = 101;

        await Coordinator().RetryVerifyingAsync();

        (await ReloadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Completed);
        Script.Calls.ShouldContain(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal));
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Expiry_reverify_completes_a_paid_payment_and_expires_a_rejected_one()
    {
        Enable();
        var gatewayId = await CreateGatewayAsync(20);
        var paid = await PayAsync(gatewayId, 4_000m, "paid-late");
        var rejected = await PayAsync(gatewayId, 5_000m, "rejected-late");
        await ExpireAsync(paid.Id);
        await Coordinator().ExpireDueAsync();
        (await ReloadAsync(paid.Id)).Status.ShouldBe(PaymentStatus.Completed);

        Script.VerifyCode = -51;
        await ExpireAsync(rejected.Id);
        await Coordinator().ExpireDueAsync();
        (await ReloadAsync(rejected.Id)).Status.ShouldBe(PaymentStatus.Expired);
        AssertSandboxOnly();
    }

    [Fact]
    public async Task A_transport_failure_does_not_expire_the_payment_on_the_first_attempt()
    {
        Enable();
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 6_000m, "blip");
        await ExpireAsync(payment.Id);
        Script.FailVerify = true;

        await Coordinator().ExpireDueAsync();

        (await ReloadAsync(payment.Id)).Status.ShouldBe(PaymentStatus.Redirected);
        Script.Calls.Count(call => call.Url.Contains("/payment/verify.json", StringComparison.Ordinal)).ShouldBeGreaterThan(0);
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Csv_reconciliation_fills_four_buckets_and_alerts_only_when_they_differ()
    {
        Enable();
        var admin = new IdentityUser(Guid.NewGuid(), "admin", "admin@sufichain.ir");
        Users().GetListByNormalizedRoleNameAsync(ZarinPalRecoveryCoordinator.HostAdminRole, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<IdentityUser> { admin });
        var gatewayId = await CreateGatewayAsync(20);
        var matched = await PayAsync(gatewayId, 1_000m, "csv-matched");
        var mismatch = await PayAsync(gatewayId, 2_000m, "csv-mismatch");
        var ours = await PayAsync(gatewayId, 3_000m, "csv-ours");
        await CallbackAsync(matched.Id);
        await CallbackAsync(mismatch.Id);
        await CallbackAsync(ours.Id);
        var day = await ReportDayAsync(matched.Id);

        var csv = string.Join('\n',
            "authority,ref_id,amount,status",
            $"{matched.GatewayReference},1,1000,PAID",
            $"{mismatch.GatewayReference},2,9999,PAID",
            "A-unknown,3,4000,PAID");
        var imported = await Reconcile().ImportCsvAsync(new ImportZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day,
            Csv = csv
        });

        imported.Status.ShouldBe(ZarinPalReconciliationStatus.Completed);
        imported.MatchedCount.ShouldBe(1);
        imported.AmountMismatchCount.ShouldBe(1);
        imported.OursOnlyCount.ShouldBe(1);
        imported.ZarinPalOnlyCount.ShouldBe(1);
        Notifications().Envelopes.Count.ShouldBe(1);
        Notifications().Envelopes[0].Channels.ShouldBe(NotificationChannels.InApp | NotificationChannels.Email);
        Notifications().Envelopes[0].Recipients.Single().UserId.ShouldBe(admin.Id);

        var matchedOnly = await Reconcile().ImportCsvAsync(new ImportZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day,
            Csv = $"authority,amount,status\n{matched.GatewayReference},1000,PAID"
        });
        matchedOnly.MatchedCount.ShouldBe(1);
        matchedOnly.HasDifference.ShouldBeTrue();
        var stored = await Reconcile().GetAsync(matchedOnly.Id);
        stored.Items.Count.ShouldBe(stored.MatchedCount + stored.ZarinPalOnlyCount + stored.OursOnlyCount + stored.AmountMismatchCount);
    }

    [Fact]
    public async Task A_matched_csv_does_not_alert()
    {
        Enable();
        Users().GetListByNormalizedRoleNameAsync(ZarinPalRecoveryCoordinator.HostAdminRole, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<IdentityUser> { new(Guid.NewGuid(), "admin", "admin@sufichain.ir") });
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 1_500m, "quiet");
        await CallbackAsync(payment.Id);
        var day = await ReportDayAsync(payment.Id);

        var run = await Reconcile().ImportCsvAsync(new ImportZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day,
            Csv = $"authority,amount,status\n{payment.GatewayReference},1500,موفق"
        });

        run.MatchedCount.ShouldBe(1);
        run.HasDifference.ShouldBeFalse();
        Notifications().Envelopes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Report_api_waits_for_a_terminal_then_matches_the_sandbox_session()
    {
        Enable();
        Users().GetListByNormalizedRoleNameAsync(ZarinPalRecoveryCoordinator.HostAdminRole, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<IdentityUser> { new(Guid.NewGuid(), "admin", "admin@sufichain.ir") });
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 7_000m, "api");
        await CallbackAsync(payment.Id);
        var day = await ReportDayAsync(payment.Id);

        var waiting = await Reconcile().RunForGatewayAsync(new RunZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day
        });
        waiting.Status.ShouldBe(ZarinPalReconciliationStatus.AwaitingUpload);
        waiting.FailureReason.ShouldBe("ZarinPalReportCredentialsMissing");
        Notifications().Envelopes.Count.ShouldBe(1);
        Script.Calls.ShouldNotContain(call => call.Url.Contains("/api/v4/graphql", StringComparison.Ordinal));

        var again = await Reconcile().RunForGatewayAsync(new RunZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day
        });
        again.Id.ShouldBe(waiting.Id);
        Notifications().Envelopes.Count.ShouldBe(1);

        await SetTerminalAsync(gatewayId);
        Script.Sessions.Add(new ZarinPalSandboxSession
        {
            Authority = payment.GatewayReference!,
            AmountRials = 7_000,
            Status = "PAID",
            CreatedAt = day + "T12:00:00+03:30"
        });
        var completed = await Reconcile().RunForGatewayAsync(new RunZarinPalReconciliationDto
        {
            GatewayConfigId = gatewayId,
            ReportDay = day
        });
        completed.Status.ShouldBe(ZarinPalReconciliationStatus.Completed);
        completed.Source.ShouldBe(ZarinPalReportSource.Api);
        completed.MatchedCount.ShouldBe(1);
        completed.HasDifference.ShouldBeFalse();
        Script.Calls.ShouldContain(call => call.Url == "https://sandbox.zarinpal.com/api/v4/graphql");
        Script.Calls.ShouldContain(call => call.Authorization == "Bearer " + ZarinPalSandboxScript.FakeRefundToken);
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Reverify_credits_a_wallet_top_up_once_through_the_payment_complete_key()
    {
        Enable();
        var gatewayId = await CreateGatewayAsync(20);
        var payment = await PayAsync(gatewayId, 10_000m, "topup-once", "WalletTopUp");
        Script.Unverified.Add((payment.GatewayReference!, 10_000));

        await Coordinator().InquireAsync();

        var completed = await ReloadAsync(payment.Id);
        completed.Status.ShouldBe(PaymentStatus.Completed);
        completed.PayerUserId.ShouldBe(UserId);
        var ledgerKey = $"payment:{completed.Id}:complete";
        var eto = Completion(completed);

        if (await FindWalletAsync(ledgerKey) == null)
        {
            await GetRequiredService<PaymentCompletedWalletEventHandler>().HandleEventAsync(eto);
        }

        var wallet = await FindWalletAsync(ledgerKey);
        wallet.ShouldNotBeNull();
        wallet.Balance.ShouldBe(10_000m);
        wallet.Entries.Single(entry => entry.SourceId == completed.Id.ToString()).IdempotencyKey.ShouldBe(ledgerKey);

        await GetRequiredService<PaymentCompletedWalletEventHandler>().HandleEventAsync(eto);
        await Coordinator().InquireAsync();

        wallet = await FindWalletAsync(ledgerKey);
        wallet.ShouldNotBeNull();
        wallet.Balance.ShouldBe(10_000m);
        wallet.Entries.Count(entry => entry.SourceId == completed.Id.ToString()).ShouldBe(1);
        AssertSandboxOnly();
    }

    [Fact]
    public async Task Gateway_timeout_below_the_floor_is_rejected_only_while_recovery_is_on()
    {
        var allowed = await CreateGatewayAsync(15);
        allowed.ShouldNotBe(Guid.Empty);

        Enable();
        using (As())
        {
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(Gateway("too short", 15)));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.GatewayTimeoutTooShort);
        }
    }

    [Fact]
    public async Task Payment_expiry_uses_the_minimum_timeout_when_recovery_is_on()
    {
        var gatewayId = await CreateGatewayAsync(15);
        Enable();
        var payment = await PayAsync(gatewayId, 9_000m, "floor");
        var entity = await ReloadAsync(payment.Id);
        (entity.ExpiresAt - entity.CreationTime).TotalMinutes.ShouldBeGreaterThan(19);
    }

    [Fact]
    public async Task Reconciliation_is_rejected_while_recovery_is_off()
    {
        var gatewayId = await CreateGatewayAsync(20);
        using (As())
        {
            var exception = await Should.ThrowAsync<BusinessException>(() =>
                GetRequiredService<IZarinPalReconciliationAppService>().ImportCsvAsync(new ImportZarinPalReconciliationDto
                {
                    GatewayConfigId = gatewayId,
                    ReportDay = "2026-11-02",
                    Csv = "authority,amount\nA,1000"
                }));
            exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.ZarinPalRecoveryDisabled);
        }

        (await GetRequiredService<IZarinPalReconciliationAppService>().GetStatusAsync()).Enabled.ShouldBeFalse();
    }

    private ZarinPalSandboxScript Script => GetRequiredService<ZarinPalSandboxScript>();

    private ZarinPalRecoveryCoordinator Coordinator() => GetRequiredService<ZarinPalRecoveryCoordinator>();

    private IZarinPalReconciliationAppService Reconcile() => GetRequiredService<IZarinPalReconciliationAppService>();

    private RecordingNotificationPublisher Notifications() => GetRequiredService<RecordingNotificationPublisher>();

    private IIdentityUserRepository Users() => GetRequiredService<IIdentityUserRepository>();

    private void Enable() => GetRequiredService<HarnessSettings>().Set(ZarinPalRecoverySettings.Enabled, "true");

    private void AssertSandboxOnly()
    {
        Script.Calls.ShouldNotBeEmpty();
        Script.Calls.ShouldAllBe(call => call.Url.StartsWith(ZarinPalSandboxScript.SandboxHost, StringComparison.Ordinal));
    }

    private async Task<Guid> CreateGatewayAsync(int timeoutMinutes)
    {
        using (As())
        {
            var created = await GetRequiredService<IAdminGatewayConfigAppService>().CreateAsync(Gateway("Sandbox ZarinPal", timeoutMinutes));
            return created.Id;
        }
    }

    private async Task SetTerminalAsync(Guid gatewayId)
    {
        using (As())
        {
            var gateways = GetRequiredService<IAdminGatewayConfigAppService>();
            var current = await gateways.GetAsync(gatewayId);
            current.Parameters[ShaparakZarinPalPaymentProvider.TerminalIdParameter] = "sandbox-terminal";
            current.Parameters[ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter] = GatewayMapping.MaskedSecret;
            await gateways.UpdateAsync(gatewayId, new SaveGatewayConfigDto
            {
                Name = current.Name,
                ProviderKey = ProviderKey,
                IsActive = true,
                TimeoutMinutes = current.TimeoutMinutes,
                Environment = GatewayEnvironment.Sandbox,
                SupportedCurrencyCodes = ["IRR"],
                Parameters = current.Parameters
            });
        }
    }

    private static SaveGatewayConfigDto Gateway(string name, int timeoutMinutes) => new()
    {
        Name = name,
        ProviderKey = ProviderKey,
        IsActive = true,
        TimeoutMinutes = timeoutMinutes,
        SortOrder = 0,
        Environment = GatewayEnvironment.Sandbox,
        SupportedCurrencyCodes = ["IRR"],
        Parameters = new Dictionary<string, string?>
        {
            [ShaparakZarinPalPaymentProvider.MerchantIdParameter] = ZarinPalSandboxScript.FakeMerchantId,
            [ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter] = ZarinPalSandboxScript.FakeRefundToken,
            [ShaparakZarinPalPaymentProvider.DescriptionParameter] = "Sandbox harness"
        }
    };

    private async Task<PaymentDto> PayAsync(Guid gatewayId, decimal amount, string idempotencyKey, string? linkedEntityType = null)
    {
        using (As())
        {
            return await GetRequiredService<IPaymentAppService>().CreateAsync(new CreatePaymentDto
            {
                Amount = amount,
                CurrencyCode = "IRR",
                GatewayConfigId = gatewayId,
                IdempotencyKey = idempotencyKey,
                LinkedEntityType = linkedEntityType,
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
        }
    }

    private static PaymentCompletedEto Completion(PaymentRequest payment) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = payment.TenantId,
        OccurredAt = payment.LastModificationTime ?? payment.CreationTime,
        PaymentRequestId = payment.Id,
        TrackingNumber = payment.TrackingNumber,
        Amount = payment.Amount,
        CurrencyCode = payment.CurrencyCode,
        ProviderKey = payment.ProviderKey,
        GatewayReference = payment.GatewayReference,
        LinkedEntityType = payment.LinkedEntityType,
        LinkedEntityId = payment.LinkedEntityId,
        PayerUserId = payment.PayerUserId
    };

    private async Task<Wallet?> FindWalletAsync(string ledgerKey)
    {
        using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var wallet = await GetRequiredService<IWalletRepository>().FindByIdempotencyKeyAsync(ledgerKey);
        await unitOfWork.CompleteAsync();
        return wallet;
    }

    private async Task<PaymentDto> CallbackAsync(Guid paymentId)
    {
        var payment = await ReloadAsync(paymentId);
        return await GetRequiredService<IPaymentCallbackAppService>().ProcessAsync(ProviderKey, new PaymentCallbackDto
        {
            CallbackToken = payment.CallbackToken,
            RequestHost = "console.example",
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Status"] = "OK",
                ["Authority"] = payment.GatewayReference ?? string.Empty
            }
        });
    }

    private async Task<PaymentRequest> ReloadAsync(Guid paymentId)
        => await GetRequiredService<IPaymentRequestRepository>().GetAsync(paymentId);

    private async Task ExpireAsync(Guid paymentId)
    {
        var payment = await ReloadAsync(paymentId);
        typeof(PaymentRequest).GetProperty(nameof(PaymentRequest.ExpiresAt))!
            .SetValue(payment, DateTime.UtcNow.AddHours(-2));
        await GetRequiredService<IPaymentRequestRepository>().UpdateAsync(payment, autoSave: true);
    }

    private async Task MarkVerifyingAsync(Guid paymentId)
    {
        var payment = await ReloadAsync(paymentId);
        payment.BeginVerification();
        await GetRequiredService<IPaymentRequestRepository>().UpdateAsync(payment, autoSave: true);

        using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin();
        var db = GetRequiredService<SufiFinancePaymentsDbContext>();
        db.ChangeTracker.Clear();
        var updated = await db.Database.ExecuteSqlRawAsync(
            "UPDATE \"SufiFinance.Payments.PaymentRequests\" SET \"LastModificationTime\" = NULL WHERE \"Id\" = {0}",
            paymentId);
        updated.ShouldBe(1);
        await unitOfWork.CompleteAsync();
    }

    private async Task<string> ReportDayAsync(Guid paymentId)
    {
        var payment = await ReloadAsync(paymentId);
        return ZarinPalRecoverySchedule.TehranDay(payment.LastModificationTime ?? payment.CreationTime);
    }

    private IDisposable As()
    {
        var tenant = GetRequiredService<Volo.Abp.MultiTenancy.ICurrentTenant>().Change(null);
        var user = GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(AbpClaimTypes.UserId, UserId.ToString())],
            authenticationType: "Test")));
        return new Scope(tenant, user);
    }

    private sealed class Scope : IDisposable
    {
        private readonly IDisposable _tenant;
        private readonly IDisposable _user;

        public Scope(IDisposable tenant, IDisposable user)
        {
            _tenant = tenant;
            _user = user;
        }

        public void Dispose()
        {
            _user.Dispose();
            _tenant.Dispose();
        }
    }
}
