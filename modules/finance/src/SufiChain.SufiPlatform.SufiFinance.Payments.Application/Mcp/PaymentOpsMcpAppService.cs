using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiFinance.Payments.Hooshvare;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Mcp;

[Authorize]
public class PaymentOpsMcpAppService : SufiApplicationService
{
    private const int MaxResults = 50;

    protected IAdminPaymentAppService Payments { get; }
    protected IAdminGatewayConfigAppService Gateways { get; }

    public PaymentOpsMcpAppService(IAdminPaymentAppService payments, IAdminGatewayConfigAppService gateways)
    {
        Payments = payments;
        Gateways = gateways;
    }

    [SufiAiMcpTool(PaymentOpsHooshvareKeys.Tools.ListPayments,
        "Lists payments. Omits redirect URIs, transport payloads, webhook bodies, and callback tokens. Does not refund or pay.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinancePaymentsPermissions.Admin)]
    public virtual async Task<object> ListPaymentsAsync(string? filter = null, string? status = null)
    {
        var page = await Payments.GetListAsync(new GetPaymentsInput
        {
            Filter = filter,
            Status = Enum.TryParse<PaymentStatus>(status, true, out var parsed) ? parsed : null,
            MaxResultCount = MaxResults
        });
        return new
        {
            page.TotalCount,
            Items = page.Items.Select(payment => MapPayment(payment)).ToList()
        };
    }

    [SufiAiMcpTool(PaymentOpsHooshvareKeys.Tools.GetPayment,
        "Returns one payment and its attempts without transport secrets or callback tokens. Does not refund or pay.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinancePaymentsPermissions.Admin)]
    public virtual async Task<object> GetPaymentAsync(Guid id) => MapPayment(await Payments.GetAsync(id), includeAttempts: true);

    [SufiAiMcpTool(PaymentOpsHooshvareKeys.Tools.ListPaymentAttempts,
        "Lists attempts for one payment. Omits webhook bodies and callback tokens.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinancePaymentsPermissions.Admin)]
    public virtual async Task<object> ListPaymentAttemptsAsync(Guid paymentId)
    {
        var payment = await Payments.GetAsync(paymentId);
        return payment.Attempts.Select(MapAttempt).ToList();
    }

    [SufiAiMcpTool(PaymentOpsHooshvareKeys.Tools.ListGatewaysMasked,
        "Lists gateway configurations without parameter secrets.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    [Authorize(SufiFinancePaymentsPermissions.ManageGateways)]
    public virtual async Task<object> ListGatewaysMaskedAsync()
    {
        var page = await Gateways.GetListAsync(new GetGatewayConfigsInput { MaxResultCount = MaxResults });
        return page.Items.Select(gateway => new
        {
            gateway.Id,
            gateway.Name,
            gateway.ProviderKey,
            gateway.IsActive,
            Environment = gateway.Environment.ToString(),
            gateway.SupportedCurrencyCodes,
            gateway.IsHealthy,
            gateway.LastHealthCheckAt
        }).ToList();
    }

    private static object MapPayment(PaymentDto payment, bool includeAttempts = false) => new
    {
        payment.Id,
        payment.TrackingNumber,
        payment.Amount,
        payment.CurrencyCode,
        payment.GatewayConfigId,
        payment.ProviderKey,
        Status = payment.Status.ToString(),
        payment.ExpiresAt,
        payment.FailureReason,
        payment.CanRefund,
        Attempts = includeAttempts ? payment.Attempts.Select(MapAttempt).ToList() : null
    };

    private static object MapAttempt(PaymentAttemptDto attempt) => new
    {
        attempt.Id,
        Type = attempt.Type.ToString(),
        attempt.Succeeded,
        attempt.ProviderCode,
        attempt.OccurredAt
    };
}
