using Microsoft.AspNetCore.Authorization;
using System.Linq.Dynamic.Core;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using Volo.Abp;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Authorize(SufiFinancePaymentsPermissions.Admin)]
public class AdminPaymentAppService : SufiApplicationService, IAdminPaymentAppService
{
    /// <summary>The Development-only sandbox provider key; used to gate manual approval.</summary>
    public const string VirtualProviderKey = "Virtual";

    private readonly IPaymentRequestRepository _paymentRepository;
    private readonly IGatewayConfigRepository _gatewayRepository;
    private readonly ISufiPaymentProviderRegistry _providerRegistry;
    private readonly IGatewayParameterProtector _parameterProtector;
    private readonly IGuidGenerator _guidGenerator;

    public AdminPaymentAppService(
        IPaymentRequestRepository paymentRepository,
        IGatewayConfigRepository gatewayRepository,
        ISufiPaymentProviderRegistry providerRegistry,
        IGatewayParameterProtector parameterProtector,
        IGuidGenerator guidGenerator)
    {
        _paymentRepository = paymentRepository;
        _gatewayRepository = gatewayRepository;
        _providerRegistry = providerRegistry;
        _parameterProtector = parameterProtector;
        _guidGenerator = guidGenerator;
    }

    public virtual async Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input)
    {
        // The grid does not show attempts. Details still load them through GetAsync.
        var query = await _paymentRepository.GetQueryableAsync();
        if (!input.Filter.IsNullOrWhiteSpace())
        {
            var filter = input.Filter!.Trim();
            if (filter.All(char.IsAsciiDigit) && long.TryParse(filter, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var trackingNumber))
            {
                query = query.Where(payment => payment.TrackingNumber == trackingNumber);
            }
            else
            {
                var needle = filter.ToUpperInvariant();
                query = query.Where(payment =>
                    (payment.ManualTransferReference != null && payment.ManualTransferReference.ToUpper().Contains(needle))
                    || (payment.GatewayReference != null && payment.GatewayReference.Contains(filter)));
            }
        }

        query = query
            .WhereIf(input.Status.HasValue, payment => payment.Status == input.Status)
            .WhereIf(!input.ProviderKey.IsNullOrWhiteSpace(), payment => payment.ProviderKey == input.ProviderKey);
        var totalCount = await AsyncExecuter.CountAsync(query);
        var sorting = input.Sorting.IsNullOrWhiteSpace() ? "CreationTime DESC" : input.Sorting!;
        var payments = await AsyncExecuter.ToListAsync(
            query.OrderBy(sorting).PageBy(input.SkipCount, input.MaxResultCount));
        return new PagedResultDto<PaymentDto>(
            totalCount,
            payments.Select(payment => PaymentAppService.Map(payment, _providerRegistry)).ToList());
    }

    public virtual async Task<PaymentDto> GetAsync(Guid id)
    {
        return PaymentAppService.Map(
            await _paymentRepository.GetAsync(id, includeDetails: true),
            _providerRegistry);
    }

    [Authorize(SufiFinancePaymentsPermissions.Refund)]
    public virtual async Task<PaymentDto> RefundAsync(Guid id, RefundPaymentDto input)
    {
        var payment = await _paymentRepository.GetAsync(id, includeDetails: true);
        // A refund must remain possible after a provider leaves the allow-list, so a
        // disabled provider (or one with no descriptor) falls back to a manual refund.
        var descriptor = _providerRegistry.TryGetDescriptor(payment.ProviderKey);
        var providerEnabled = descriptor != null && _providerRegistry.IsEnabled(payment.ProviderKey);
        if (payment.Status != PaymentStatus.Completed)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status);
        }

        if (descriptor is null || !descriptor.SupportsRefund || !providerEnabled)
        {
            payment.RequestManualRefund(input.Reason, _guidGenerator.Create(), Clock.Now);
            payment.AddAttempt(
                _guidGenerator.Create(),
                PaymentAttemptType.Refund,
                succeeded: false,
                System.Text.Json.JsonSerializer.Serialize(new { input.Reason }),
                PaymentAppService.SerializeResponse(null, "RefundRequested", payment.Amount),
                Clock.Now);
            await _paymentRepository.UpdateAsync(payment, autoSave: true);
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        var gateway = await _gatewayRepository.GetAsync(payment.GatewayConfigId);
        PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor!, gateway);
        if (payment.GatewayReference.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.GatewayReferenceRequired);
        }

        var result = await _providerRegistry.GetProvider(payment.ProviderKey).RefundAsync(new PaymentRefundContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            payment.GatewayReference!,
            gateway.Environment,
            _parameterProtector.Unprotect(gateway.Parameters)));
        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Refund,
            result.Succeeded,
            System.Text.Json.JsonSerializer.Serialize(new { input.Reason }),
            PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.RefundedAmount),
            Clock.Now,
            result.RawCode,
            result.ProviderRefundReference);

        if (!result.Succeeded || result.RefundedAmount != payment.Amount)
        {
            await _paymentRepository.UpdateAsync(payment, autoSave: true);
            throw new BusinessException(result.MessageKey ?? SufiFinancePaymentsErrorCodes.VerifiedAmountMismatch);
        }

        payment.MarkRefunded(
            result.RefundedAmount.Value,
            result.ProviderRefundReference,
            _guidGenerator.Create(),
            Clock.Now);
        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        return PaymentAppService.Map(payment, _providerRegistry);
    }

    public virtual async Task<PaymentDto> DecideVirtualAsync(long trackingNumber, bool approve)
    {
        var payment = await _paymentRepository.FindByTrackingNumberAsync(trackingNumber)
            ?? throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(PaymentRequest), trackingNumber);

        // The allow-list is the primary switch: when Virtual is not enabled (Core /
        // Staging / Production), the approval path must not reveal that it exists.
        if (!_providerRegistry.IsEnabled(payment.ProviderKey))
        {
            throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(PaymentRequest), trackingNumber);
        }

        if (!string.Equals(payment.ProviderKey, VirtualProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status)
                .WithData("ProviderKey", payment.ProviderKey);
        }

        // A second click must not call Complete again. The first success already
        // published PaymentCompletedEto, and that event credits a wallet top-up once.
        if (approve && payment.Status == PaymentStatus.Completed)
        {
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        if (!approve && payment.Status == PaymentStatus.Failed)
        {
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        if (payment.Status != PaymentStatus.Redirected)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status)
                .WithData("ProviderKey", payment.ProviderKey);
        }

        var gateway = await _gatewayRepository.GetAsync(payment.GatewayConfigId);
        var descriptor = _providerRegistry.GetDescriptor(payment.ProviderKey);
        PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);
        payment.BeginVerification();
        var result = await _providerRegistry.GetProvider(payment.ProviderKey).VerifyAsync(new PaymentCallbackContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            payment.GatewayReference,
            gateway.Environment,
            _parameterProtector.Unprotect(gateway.Parameters),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Decision"] = approve ? "Approve" : "Reject",
                ["virtualReference"] = payment.GatewayReference!
            }));
        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Verify,
            result.Succeeded,
            "{}",
            PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount),
            Clock.Now,
            result.RawCode,
            result.ProviderReference);

        if (result.Succeeded && result.VerifiedAmount == payment.Amount)
        {
            if (await PaymentSettlement.HasDuplicateReferenceAsync(_paymentRepository, payment, result.ProviderReference))
            {
                payment.Fail(SufiFinancePaymentsErrorCodes.DuplicateProviderReference, _guidGenerator.Create(), Clock.Now);
            }
            else
            {
                PaymentSettlement.ApplyEvidence(payment, result);
                payment.Complete(result.VerifiedAmount.Value, result.ProviderReference, _guidGenerator.Create(), Clock.Now);
            }
        }
        else
        {
            payment.Fail(result.MessageKey ?? "PaymentVerificationFailed", _guidGenerator.Create(), Clock.Now);
        }

        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        return PaymentAppService.Map(payment, _providerRegistry);
    }

    public virtual Task<PaymentDto> DecideManualAsync(Guid id, bool approve) =>
        ApplyManualDecisionAsync(id, approve, rejectionReason: null);

    public virtual Task<PaymentDto> DecideManualAsync(Guid id, DecideManualPaymentDto input)
    {
        var reason = input.Reason?.Trim();
        if (!input.Approve && (string.IsNullOrWhiteSpace(reason) || reason.Length > SufiFinancePaymentsConsts.FailureReasonLength))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.RejectReasonRequired);
        }

        return ApplyManualDecisionAsync(id, input.Approve, input.Approve ? null : reason);
    }

    protected virtual async Task<PaymentDto> ApplyManualDecisionAsync(Guid id, bool approve, string? rejectionReason)
    {
        var payment = await _paymentRepository.GetAsync(id, includeDetails: true);
        if (!_providerRegistry.IsEnabled(payment.ProviderKey)
            || !string.Equals(payment.ProviderKey, ManualPaymentProviderConsts.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(PaymentRequest), id);
        }

        if (approve && payment.Status == PaymentStatus.Completed)
        {
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        if (!approve && payment.Status == PaymentStatus.Failed)
        {
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        if (payment.Status != PaymentStatus.PendingManual)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status)
                .WithData("ProviderKey", payment.ProviderKey);
        }

        var gateway = await _gatewayRepository.GetAsync(payment.GatewayConfigId);
        var descriptor = _providerRegistry.GetDescriptor(payment.ProviderKey);
        PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);

        if (approve)
        {
            payment.BeginManualReview();
        }

        var result = await _providerRegistry.GetProvider(payment.ProviderKey).VerifyAsync(new PaymentCallbackContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            payment.GatewayReference,
            gateway.Environment,
            _parameterProtector.Unprotect(gateway.Parameters),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [ManualPaymentProviderConsts.DecisionParameter] = approve
                    ? ManualPaymentProviderConsts.ApprovalDecision
                    : ManualPaymentProviderConsts.RejectionDecision,
                [ManualPaymentProviderConsts.TransferReferenceParameter] = payment.ManualTransferReference ?? string.Empty
            }));
        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Verify,
            result.Succeeded,
            "{}",
            PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount),
            Clock.Now,
            result.RawCode,
            result.ProviderReference);

        if (result.Succeeded && result.VerifiedAmount == payment.Amount)
        {
            if (await PaymentSettlement.HasDuplicateReferenceAsync(_paymentRepository, payment, result.ProviderReference))
            {
                payment.Fail(SufiFinancePaymentsErrorCodes.DuplicateProviderReference, _guidGenerator.Create(), Clock.Now);
            }
            else
            {
                PaymentSettlement.ApplyEvidence(payment, result);
                payment.Complete(result.VerifiedAmount.Value, result.ProviderReference, _guidGenerator.Create(), Clock.Now);
            }
        }
        else
        {
            payment.Fail(rejectionReason ?? result.MessageKey ?? "PaymentVerificationFailed", _guidGenerator.Create(), Clock.Now);
        }

        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        return PaymentAppService.Map(payment, _providerRegistry);
    }
}
