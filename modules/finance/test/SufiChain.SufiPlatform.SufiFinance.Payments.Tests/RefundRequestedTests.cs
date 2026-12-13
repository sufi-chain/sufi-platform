using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class RefundRequestedTests
{
    [Fact]
    public void Unsupported_provider_records_refund_requested_without_throwing()
    {
        var now = new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc);
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            tenantId: null,
            payerUserId: Guid.NewGuid(),
            trackingNumber: 42,
            amount: 1250m,
            currencyCode: "IRR",
            gatewayConfigId: Guid.NewGuid(),
            providerKey: "Shaparak.IranKish",
            callbackToken: "callback-token",
            publicOrigin: "https://pay.example",
            expiresAt: now.AddMinutes(30));
        payment.MarkRedirected("gateway-ref");
        payment.BeginVerification();
        payment.Complete(1250m, "gateway-ref", Guid.NewGuid(), now);

        payment.RequestManualRefund("provider has no refund API", Guid.NewGuid(), now);

        payment.Status.ShouldBe(PaymentStatus.RefundRequested);
        payment.GetDistributedEvents().ShouldContain(entry => entry.EventData is ETOs.PaymentRefundRequestedEto);
    }

    [Fact]
    public void Requesting_a_refund_twice_stays_idempotent()
    {
        var now = new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc);
        var payment = CompletedPayment(now);

        payment.RequestManualRefund("manual", Guid.NewGuid(), now);
        payment.RequestManualRefund("manual", Guid.NewGuid(), now);

        payment.GetDistributedEvents().Count(entry => entry.EventData is ETOs.PaymentRefundRequestedEto).ShouldBe(1);
    }

    private static PaymentRequest CompletedPayment(DateTime now)
    {
        var payment = new PaymentRequest(
            Guid.NewGuid(),
            tenantId: null,
            payerUserId: null,
            trackingNumber: 7,
            amount: 10m,
            currencyCode: "IRT",
            gatewayConfigId: Guid.NewGuid(),
            providerKey: "Virtual",
            callbackToken: "callback-token",
            publicOrigin: "https://pay.example",
            expiresAt: now.AddMinutes(30));
        payment.MarkRedirected("ref");
        payment.BeginVerification();
        payment.Complete(10m, "ref", Guid.NewGuid(), now);
        return payment;
    }
}
