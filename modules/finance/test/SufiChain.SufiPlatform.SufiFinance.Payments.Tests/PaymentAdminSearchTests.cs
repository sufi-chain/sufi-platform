using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class PaymentAdminSearchTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AdminPayments_Search_ManualTransferReference_Finds()
    {
        var match = Payment(4, "auth-4", "QA-REF-2711-C");
        var other = Payment(5, "auth-5", "OTHER");
        var admin = Admin(match, other);

        var found = await admin.GetListAsync(new GetPaymentsInput { Filter = "qa-ref-2711-c", MaxResultCount = 20 });

        found.TotalCount.ShouldBe(1);
        found.Items.Single().TrackingNumber.ShouldBe(4);
    }

    [Fact]
    public async Task AdminPayments_Search_Digits_ExactTrackingOnly()
    {
        var six = Payment(6, "auth", null);
        var containsSix = Payment(5, "gateway-6", null);
        var admin = Admin(six, containsSix);

        var found = await admin.GetListAsync(new GetPaymentsInput { Filter = "6", MaxResultCount = 20 });

        found.Items.Select(item => item.TrackingNumber).ShouldBe([6L]);
    }

    [Fact]
    public void PaymentDto_ManualCompleted_HasRefundUnavailableReason()
    {
        var manual = Payment(7, "manual-7", "QA-REF");
        manual.BeginManualReview();
        manual.Complete(100m, "QA-REF", Guid.NewGuid(), Now);
        var registry = Substitute.For<ISufiPaymentProviderRegistry>();
        registry.TryGetDescriptor("Manual").Returns(new ProviderDescriptor("Manual", "Bank transfer", ["USD"]));
        registry.TryGetDescriptor("ZarinPal").Returns(new ProviderDescriptor(
            "ZarinPal", "ZarinPal", ["IRR"], supportsRefund: true));

        var completed = PaymentAppService.Map(manual, registry);
        completed.CanRefund.ShouldBeFalse();
        completed.RefundUnavailableReason.ShouldBe("Payments:RefundUnavailableProvider");

        var open = PaymentAppService.Map(Payment(8, "authority", null, "ZarinPal"), registry);
        open.CanRefund.ShouldBeFalse();
        open.RefundUnavailableReason.ShouldBe("Payments:RefundUnavailableStatus");
    }

    private static AdminPaymentAppService Admin(params PaymentRequest[] payments)
    {
        var rows = payments.ToList();
        var repo = Substitute.For<IPaymentRequestRepository>();
        repo.GetQueryableAsync().Returns(rows.AsQueryable());
        var executer = Substitute.For<IAsyncQueryableExecuter>();
        executer.CountAsync(Arg.Any<IQueryable<PaymentRequest>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IQueryable<PaymentRequest>>().Count());
        executer.ToListAsync(Arg.Any<IQueryable<PaymentRequest>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IQueryable<PaymentRequest>>().ToList());
        var registry = Substitute.For<ISufiPaymentProviderRegistry>();
        registry.TryGetDescriptor(Arg.Any<string>()).Returns(call =>
            new ProviderDescriptor(call.Arg<string>(), call.Arg<string>(), ["USD"]));
        var services = new ServiceCollection();
        services.AddSingleton(executer);
        return new AdminPaymentAppService(
            repo,
            Substitute.For<IGatewayConfigRepository>(),
            registry,
            new Passthrough(),
            SimpleGuidGenerator.Instance)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
    }

    private static PaymentRequest Payment(long tracking, string gatewayReference, string? transferReference, string providerKey = "Manual")
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            tracking,
            100m,
            "USD",
            Guid.NewGuid(),
            providerKey,
            "callback-token",
            "https://pay.example",
            Now.AddMinutes(20));
        if (providerKey == "Manual")
        {
            payment.MarkPendingManual(gatewayReference);
            if (!string.IsNullOrWhiteSpace(transferReference))
            {
                payment.RecordManualTransfer(transferReference, null);
            }
        }
        else
        {
            payment.MarkRedirected(gatewayReference);
        }

        return payment;
    }

    private sealed class Passthrough : IGatewayParameterProtector
    {
        public IReadOnlyDictionary<string, string> Protect(IReadOnlyDictionary<string, string> parameters) => parameters;
        public IReadOnlyDictionary<string, string> Unprotect(IReadOnlyDictionary<string, string> parameters) => parameters;
    }
}
