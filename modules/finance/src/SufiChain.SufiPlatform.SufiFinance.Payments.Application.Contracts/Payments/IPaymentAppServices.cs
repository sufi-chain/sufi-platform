using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IPaymentAppService : IApplicationService
{
    Task<PaymentDto> CreateAsync(CreatePaymentDto input);
    Task<PaymentDto> GetAsync(Guid id);
    Task<PaymentDto> GetByTrackingNumberAsync(long trackingNumber);
    Task<List<GatewayConfigDto>> GetCompatibleGatewaysAsync(string currencyCode);
    Task<PaymentDto> SubmitManualTransferAsync(Guid id, SubmitManualTransferDto input);

    /// <summary>Payer cancel of an open bank transfer that has no reference yet.</summary>
    Task<PaymentDto> CancelManualTransferAsync(Guid id);

    /// <summary>Pending manual payments among <paramref name="paymentIds"/> owned by the current user.</summary>
    Task<List<Guid>> GetResumableManualTransferIdsAsync(List<Guid> paymentIds);
}

public interface IPaymentCallbackAppService : IApplicationService
{
    Task<PaymentDto> ProcessAsync(string providerKey, PaymentCallbackDto input);
    Task ProcessWebhookAsync(string providerKey, PaymentWebhookDto input);
}

public interface IAdminPaymentAppService : IApplicationService
{
    Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input);
    Task<PaymentDto> GetAsync(Guid id);
    Task<PaymentDto> RefundAsync(Guid id, RefundPaymentDto input);
    Task<PaymentDto> DecideVirtualAsync(long trackingNumber, bool approve);
    Task<PaymentDto> DecideManualAsync(Guid id, bool approve);

    /// <summary>Reject stores <see cref="DecideManualPaymentDto.Reason"/>. Approve ignores it.</summary>
    Task<PaymentDto> DecideManualAsync(Guid id, DecideManualPaymentDto input);
}
