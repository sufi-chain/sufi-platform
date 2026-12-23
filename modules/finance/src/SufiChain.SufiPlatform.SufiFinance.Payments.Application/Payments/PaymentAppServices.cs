using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Authorize(SufiFinancePaymentsPermissions.Default)]
public class PaymentAppService : SufiApplicationService, IPaymentAppService
{
    private readonly IPaymentRequestRepository _paymentRepository;
    private readonly IGatewayConfigRepository _gatewayRepository;
    private readonly IPaymentTrackingNumberProvider _trackingNumberProvider;
    private readonly ISufiPaymentProviderRegistry _providerRegistry;
    private readonly IGatewayParameterProtector _parameterProtector;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IConfiguration _configuration;
    private readonly IPaymentPublicBaseUrlResolver _publicBaseUrlResolver;
    private readonly ZarinPalRecoverySettingsReader _recoverySettings;

    public PaymentAppService(
        IPaymentRequestRepository paymentRepository,
        IGatewayConfigRepository gatewayRepository,
        IPaymentTrackingNumberProvider trackingNumberProvider,
        ISufiPaymentProviderRegistry providerRegistry,
        IGatewayParameterProtector parameterProtector,
        IGuidGenerator guidGenerator,
        IConfiguration configuration,
        IPaymentPublicBaseUrlResolver publicBaseUrlResolver,
        ZarinPalRecoverySettingsReader recoverySettings)
    {
        _paymentRepository = paymentRepository;
        _gatewayRepository = gatewayRepository;
        _trackingNumberProvider = trackingNumberProvider;
        _providerRegistry = providerRegistry;
        _parameterProtector = parameterProtector;
        _guidGenerator = guidGenerator;
        _configuration = configuration;
        _publicBaseUrlResolver = publicBaseUrlResolver;
        _recoverySettings = recoverySettings;
    }

    public virtual async Task<PaymentDto> CreateAsync(CreatePaymentDto input)
    {
        if (!input.IdempotencyKey.IsNullOrWhiteSpace())
        {
            var existing = await _paymentRepository.FindByIdempotencyKeyAsync(input.IdempotencyKey!);
            if (existing != null)
            {
                EnsureOwned(existing);
                return Map(existing, _providerRegistry);
            }
        }

        var gateway = await _gatewayRepository.GetAsync(input.GatewayConfigId);
        var currencyCode = input.CurrencyCode.Trim().ToUpperInvariant();
        if (!gateway.IsActive || !gateway.SupportsCurrency(currencyCode))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnsupportedCurrency)
                .WithData("CurrencyCode", currencyCode);
        }

        var descriptor = _providerRegistry.GetDescriptor(gateway.ProviderKey);
        if (!descriptor.SupportedCurrencyCodes.Contains(currencyCode, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnsupportedCurrency)
                .WithData("ProviderKey", descriptor.Key)
                .WithData("CurrencyCode", currencyCode);
        }
        EnsureEnvironmentAllowed(_providerRegistry, descriptor, gateway);

        var callbackToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var publicOrigin = await _publicBaseUrlResolver.ResolveAsync(CurrentTenant.Id);
        var payment = new PaymentRequest(
            _guidGenerator.Create(),
            CurrentTenant.Id,
            CurrentUser.Id,
            await _trackingNumberProvider.GetNextAsync(CurrentTenant.Id),
            input.Amount,
            currencyCode,
            gateway.Id,
            gateway.ProviderKey,
            callbackToken,
            publicOrigin,
            Clock.Now.AddMinutes(await EffectiveTimeoutMinutesAsync(gateway)),
            input.IdempotencyKey,
            input.LinkedEntityType,
            input.LinkedEntityId,
            input.PayerRedirectUri);

        var provider = _providerRegistry.GetProvider(gateway.ProviderKey);
        var result = await provider.RequestAsync(new PaymentProviderContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            BuildCallbackUrl(publicOrigin, gateway.ProviderKey, callbackToken),
            gateway.Environment,
            _parameterProtector.Unprotect(gateway.Parameters)));

        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Request,
            result.Succeeded,
            "{}",
            SerializeResponse(result.RawCode, result.MessageKey),
            Clock.Now,
            result.RawCode,
            result.GatewayReference);

        if (result.Succeeded && !result.GatewayReference.IsNullOrWhiteSpace() && result.Transport != null)
        {
            if (result.Transport is GatewayTransport.InstructionsTransport)
            {
                payment.MarkPendingManual(result.GatewayReference!);
            }
            else
            {
                payment.MarkRedirected(result.GatewayReference!);
            }
        }
        else
        {
            payment.Fail(result.MessageKey ?? "PaymentRequestFailed", _guidGenerator.Create(), Clock.Now);
        }

        await _paymentRepository.InsertAsync(payment, autoSave: true);
        var dto = Map(payment, _providerRegistry);
        dto.Transport = MapTransport(result.Transport);
        return dto;
    }

    public virtual async Task<PaymentDto> GetAsync(Guid id)
    {
        var payment = await _paymentRepository.GetAsync(id, includeDetails: true);
        EnsureOwned(payment);
        var dto = Map(payment, _providerRegistry);
        if (payment.Status == PaymentStatus.PendingManual
            && string.Equals(payment.ProviderKey, ManualPaymentProviderConsts.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            var gateway = await _gatewayRepository.FindAsync(payment.GatewayConfigId);
            if (gateway != null)
            {
                dto.Transport = InstructionsTransport(_parameterProtector.Unprotect(gateway.Parameters), payment);
            }
        }

        return dto;
    }

    public virtual async Task<PaymentDto> GetByTrackingNumberAsync(long trackingNumber)
    {
        var payment = await _paymentRepository.FindByTrackingNumberAsync(trackingNumber)
            ?? throw new EntityNotFoundException(typeof(PaymentRequest), trackingNumber);
        EnsureOwned(payment);
        return Map(payment, _providerRegistry);
    }

    public virtual async Task<PaymentDto> SubmitManualTransferAsync(Guid id, SubmitManualTransferDto input)
    {
        var payment = await _paymentRepository.GetAsync(id, includeDetails: true);
        if (payment.PayerUserId.HasValue && payment.PayerUserId != CurrentUser.Id)
        {
            throw new EntityNotFoundException(typeof(PaymentRequest), id);
        }

        if (!string.Equals(payment.ProviderKey, ManualPaymentProviderConsts.ProviderKey, StringComparison.OrdinalIgnoreCase)
            || !_providerRegistry.IsEnabled(payment.ProviderKey))
        {
            throw new EntityNotFoundException(typeof(PaymentRequest), id);
        }

        if (PaymentVerificationLock.IsTerminal(payment.Status) || payment.Status == PaymentStatus.RefundRequested)
        {
            return Map(payment, _providerRegistry);
        }

        if (payment.Status != PaymentStatus.PendingManual)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status);
        }

        var gateway = await _gatewayRepository.GetAsync(payment.GatewayConfigId);
        EnsureEnvironmentAllowed(_providerRegistry, _providerRegistry.GetDescriptor(payment.ProviderKey), gateway);
        var normalizedReference = input.TransferReference.Trim();
        var normalizedNote = input.ReceiptNote.IsNullOrWhiteSpace() ? null : input.ReceiptNote.Trim();
        if (string.Equals(payment.ManualTransferReference, normalizedReference, StringComparison.Ordinal)
            && (normalizedNote == null || string.Equals(payment.ManualReceiptNote, normalizedNote, StringComparison.Ordinal)))
        {
            var unchanged = Map(payment, _providerRegistry);
            unchanged.Transport = InstructionsTransport(_parameterProtector.Unprotect(gateway.Parameters), payment);
            return unchanged;
        }

        payment.RecordManualTransfer(normalizedReference, normalizedNote);
        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Request,
            succeeded: true,
            "{}",
            SerializeResponse("SUBMITTED", "Payments:TransferSubmitted"),
            Clock.Now,
            "SUBMITTED",
            payment.ManualTransferReference);
        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        var dto = Map(payment, _providerRegistry);
        dto.Transport = InstructionsTransport(_parameterProtector.Unprotect(gateway.Parameters), payment);
        return dto;
    }

    public virtual async Task<PaymentDto> CancelManualTransferAsync(Guid id)
    {
        var payment = await _paymentRepository.GetAsync(id, includeDetails: true);
        if (payment.PayerUserId.HasValue && payment.PayerUserId != CurrentUser.Id)
        {
            throw new EntityNotFoundException(typeof(PaymentRequest), id);
        }

        if (!string.Equals(payment.ProviderKey, ManualPaymentProviderConsts.ProviderKey, StringComparison.OrdinalIgnoreCase)
            || payment.Status != PaymentStatus.PendingManual)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status)
                .WithData("ProviderKey", payment.ProviderKey);
        }

        if (!payment.ManualTransferReference.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status)
                .WithData("ManualTransferReference", payment.ManualTransferReference);
        }

        payment.Fail(ManualTransferSettings.CancelledByPayer, _guidGenerator.Create(), Clock.Now);
        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        return Map(payment, _providerRegistry);
    }

    public virtual async Task<List<Guid>> GetResumableManualTransferIdsAsync(List<Guid> paymentIds)
    {
        var owner = CurrentUser.Id;
        if (owner == null || paymentIds == null || paymentIds.Count == 0)
        {
            return [];
        }

        var ids = paymentIds.Distinct().ToList();
        var query = await _paymentRepository.GetQueryableAsync();
        return await AsyncExecuter.ToListAsync(query
            .Where(payment => ids.Contains(payment.Id)
                && payment.Status == PaymentStatus.PendingManual
                && payment.PayerUserId == owner)
            .Select(payment => payment.Id));
    }

    public virtual async Task<List<GatewayConfigDto>> GetCompatibleGatewaysAsync(string currencyCode)
    {
        var gateways = await _gatewayRepository.GetCompatibleListAsync(currencyCode.Trim().ToUpperInvariant());
        return gateways
            .Where(gateway => gateway.IsHealthy != false)
            // A gateway whose provider is not on the allow-list is never offered,
            // even in an allowed environment (for example composed-but-disabled Stripe).
            .Where(gateway => _providerRegistry.IsEnabled(gateway.ProviderKey))
            .Select(gateway => (Gateway: gateway, Descriptor: _providerRegistry.TryGetDescriptor(gateway.ProviderKey)))
            .Where(item => item.Descriptor != null && !IsEnvironmentBlocked(_providerRegistry, item.Descriptor!, item.Gateway))
            .Select(item => GatewayMapping.Map(item.Gateway, _providerRegistry))
            .ToList();
    }

    internal static PaymentDto Map(PaymentRequest payment, ISufiPaymentProviderRegistry providerRegistry)
    {
        // History mapping must survive a provider that was removed from the allow-list.
        var supportsRefund = providerRegistry.TryGetDescriptor(payment.ProviderKey)?.SupportsRefund == true;
        var canRefund = payment.Status == PaymentStatus.Completed && supportsRefund;

        return new PaymentDto
        {
            Id = payment.Id,
            TrackingNumber = payment.TrackingNumber,
            Amount = payment.Amount,
            CurrencyCode = payment.CurrencyCode,
            GatewayConfigId = payment.GatewayConfigId,
            ProviderKey = payment.ProviderKey,
            Status = payment.Status,
            GatewayReference = payment.GatewayReference,
            ExpiresAt = payment.ExpiresAt,
            FailureReason = payment.FailureReason,
            PublicOrigin = payment.PublicOrigin,
            PayerRedirectUri = payment.PayerRedirectUri,
            CanRefund = canRefund,
            RefundUnavailableReason = canRefund
                ? null
                : supportsRefund
                    ? "Payments:RefundUnavailableStatus"
                    : "Payments:RefundUnavailableProvider",
            LinkedEntityType = payment.LinkedEntityType,
            LinkedEntityId = payment.LinkedEntityId,
            ManualTransferReference = payment.ManualTransferReference,
            ManualReceiptNote = payment.ManualReceiptNote,
            Attempts = payment.Attempts
                .OrderBy(attempt => attempt.OccurredAt)
                .Select(attempt => new PaymentAttemptDto
                {
                    Id = attempt.Id,
                    Type = attempt.Type,
                    Succeeded = attempt.Succeeded,
                    ProviderCode = attempt.ProviderCode,
                    ProviderReference = attempt.ProviderReference,
                    OccurredAt = attempt.OccurredAt
                })
                .ToList()
        };
    }

    internal static string SerializeResponse(string? rawCode, string? messageKey, decimal? amount = null)
    {
        return JsonSerializer.Serialize(new { rawCode, messageKey, amount });
    }

    private async Task<int> EffectiveTimeoutMinutesAsync(GatewayConfig gateway)
    {
        var options = await _recoverySettings.GetAsync();
        if (!options.Enabled)
        {
            return gateway.TimeoutMinutes;
        }

        var provider = _providerRegistry.GetProvider(gateway.ProviderKey);
        if (provider is not IZarinPalRecoveryGateway)
        {
            return gateway.TimeoutMinutes;
        }

        return Math.Max(gateway.TimeoutMinutes, options.MinimumTimeoutMinutes);
    }

    internal static void EnsureEnvironmentAllowed(
        ISufiPaymentProviderRegistry registry,
        ProviderDescriptor descriptor,
        GatewayConfig gateway)
    {
        if (IsEnvironmentBlocked(registry, descriptor, gateway))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.GatewayEnvironmentNotAllowed)
                .WithData("ProviderKey", descriptor.Key)
                .WithData("Environment", gateway.Environment);
        }
    }

    internal static bool IsEnvironmentBlocked(
        ISufiPaymentProviderRegistry registry,
        ProviderDescriptor descriptor,
        GatewayConfig gateway)
    {
        return (descriptor.IsSandboxOnly && gateway.Environment == GatewayEnvironment.Production)
            || !registry.IsEnvironmentAllowed(gateway.Environment);
    }

    private static PaymentTransportDto? MapTransport(GatewayTransport? transport)
    {
        return transport switch
        {
            GatewayTransport.RedirectTransport redirect => new PaymentTransportDto
            {
                Type = "Redirect",
                Url = redirect.Url.ToString()
            },
            GatewayTransport.FormTransport form => new PaymentTransportDto
            {
                Type = "Form",
                Url = form.Url.ToString(),
                HiddenFields = form.HiddenFields.ToDictionary()
            },
            GatewayTransport.InstructionsTransport instructions => new PaymentTransportDto
            {
                Type = ManualPaymentProviderConsts.TransportType,
                HiddenFields = new Dictionary<string, string>(instructions.Fields, StringComparer.OrdinalIgnoreCase)
            },
            _ => null
        };
    }

    internal static PaymentTransportDto InstructionsTransport(
        IReadOnlyDictionary<string, string> parameters,
        PaymentRequest payment)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        CopyIfPresent(parameters, fields, ManualPaymentProviderConsts.BankNameParameter);
        CopyIfPresent(parameters, fields, ManualPaymentProviderConsts.AccountHolderParameter);
        CopyIfPresent(parameters, fields, ManualPaymentProviderConsts.IbanParameter);
        CopyIfPresent(parameters, fields, ManualPaymentProviderConsts.InstructionsParameter);
        fields[ManualPaymentProviderConsts.TrackingNumberParameter] = payment.TrackingNumber.ToString();
        fields[ManualPaymentProviderConsts.AmountParameter] = payment.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        fields[ManualPaymentProviderConsts.CurrencyCodeParameter] = payment.CurrencyCode;
        return new PaymentTransportDto
        {
            Type = ManualPaymentProviderConsts.TransportType,
            HiddenFields = fields
        };
    }

    private static void CopyIfPresent(
        IReadOnlyDictionary<string, string> source,
        Dictionary<string, string> target,
        string key)
    {
        if (source.TryGetValue(key, out var value) && !value.IsNullOrWhiteSpace())
        {
            target[key] = value;
        }
    }

    protected virtual string BuildCallbackUrl(string publicOrigin, string providerKey, string callbackToken)
    {
        return PaymentCallbackUrls.Build(publicOrigin, providerKey, callbackToken);
    }

    private void EnsureOwned(PaymentRequest payment)
    {
        if (!CurrentUser.Id.HasValue || payment.PayerUserId != CurrentUser.Id)
        {
            throw new EntityNotFoundException(typeof(PaymentRequest), payment.Id);
        }
    }
}

[AllowAnonymous]
public class PaymentCallbackAppService : SufiApplicationService, IPaymentCallbackAppService
{
    private readonly IPaymentRequestRepository _paymentRepository;
    private readonly IGatewayConfigRepository _gatewayRepository;
    private readonly ISufiPaymentProviderRegistry _providerRegistry;
    private readonly IGatewayParameterProtector _parameterProtector;
    private readonly IGuidGenerator _guidGenerator;
    private readonly PaymentVerificationLock _verificationLock;
    private readonly ILocalEventBus _localEventBus;
    private readonly ILogger<PaymentCallbackAppService> _logger;

    public PaymentCallbackAppService(
        IPaymentRequestRepository paymentRepository,
        IGatewayConfigRepository gatewayRepository,
        ISufiPaymentProviderRegistry providerRegistry,
        IGatewayParameterProtector parameterProtector,
        IGuidGenerator guidGenerator,
        PaymentVerificationLock verificationLock,
        ILocalEventBus localEventBus,
        ILogger<PaymentCallbackAppService> logger)
    {
        _paymentRepository = paymentRepository;
        _gatewayRepository = gatewayRepository;
        _providerRegistry = providerRegistry;
        _parameterProtector = parameterProtector;
        _guidGenerator = guidGenerator;
        _verificationLock = verificationLock;
        _localEventBus = localEventBus;
        _logger = logger;
    }

    public virtual Task<PaymentDto> ProcessAsync(string providerKey, PaymentCallbackDto input)
    {
        return ProcessCallbackAsync(providerKey, input);
    }

    private async Task<PaymentDto> ProcessCallbackAsync(string providerKey, PaymentCallbackDto input)
    {
        var payment = await _paymentRepository.FindByCallbackTokenAsync(input.CallbackToken)
            ?? throw new EntityNotFoundException(typeof(PaymentRequest), input.CallbackToken);

        using (CurrentTenant.Change(payment.TenantId))
        {
            EnsureCallbackHostMatches(payment, input.RequestHost);

            if (!string.Equals(payment.ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException(SufiFinancePaymentsErrorCodes.ProviderKeyMismatch);
            }

            return await _verificationLock.ExecuteAsync(
                payment.Id,
                () => VerifyCallbackAsync(providerKey, payment.Id, input),
                () => ReadCurrentAsync(payment.Id));
        }
    }

    private void EnsureCallbackHostMatches(PaymentRequest payment, string? requestHost)
    {
        if (payment.PublicOrigin.IsNullOrWhiteSpace())
        {
            _logger.LogWarning(
                "Payment {PaymentId} callback rejected: PublicOrigin is missing.",
                payment.Id);
            throw new EntityNotFoundException(typeof(PaymentRequest), payment.CallbackToken);
        }

        string expectedHost;
        try
        {
            expectedHost = new Uri(PaymentCallbackUrls.ValidatePublicOrigin(payment.PublicOrigin)).Host;
        }
        catch (BusinessException)
        {
            _logger.LogWarning(
                "Payment {PaymentId} callback rejected: PublicOrigin '{PublicOrigin}' is invalid.",
                payment.Id,
                payment.PublicOrigin);
            throw new EntityNotFoundException(typeof(PaymentRequest), payment.CallbackToken);
        }

        if (!TenantDomainName.TryNormalizeHost(requestHost, out var actualHost)
            || !string.Equals(actualHost, expectedHost, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Payment {PaymentId} callback host mismatch. Expected {ExpectedHost}, got {ActualHost}.",
                payment.Id,
                expectedHost,
                requestHost);
            throw new EntityNotFoundException(typeof(PaymentRequest), payment.CallbackToken);
        }
    }

    private async Task<PaymentDto> VerifyCallbackAsync(string providerKey, Guid paymentId, PaymentCallbackDto input)
    {
        var payment = await _paymentRepository.GetAsync(paymentId, includeDetails: true);
        if (!string.Equals(payment.ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ProviderKeyMismatch);
        }

        if (PaymentVerificationLock.IsTerminal(payment.Status))
        {
            await PublishObservedFailureAsync(payment);
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        // The Virtual redirect lands here with a reference and no decision. Failing
        // that return would close the payment before an admin can confirm it, so the
        // wallet top-up event would never be published. A later approve or reject
        // still goes through verify and Complete.
        if (payment.Status == PaymentStatus.Redirected && IsVirtualReturnWithoutDecision(providerKey, input))
        {
            return PaymentAppService.Map(payment, _providerRegistry);
        }

        if (payment.Status == PaymentStatus.Redirected)
        {
            payment.BeginVerification();
        }
        else if (payment.Status != PaymentStatus.Verifying)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status);
        }

        var gateway = await _gatewayRepository.GetAsync(payment.GatewayConfigId);
        PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, _providerRegistry.GetDescriptor(providerKey), gateway);
        var result = await _providerRegistry.GetProvider(providerKey).VerifyAsync(new PaymentCallbackContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            payment.GatewayReference,
            gateway.Environment,
            _parameterProtector.Unprotect(gateway.Parameters),
            input.Values));

        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Verify,
            result.Succeeded,
            "{}",
            PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount),
            Clock.Now,
            result.RawCode,
            result.ProviderReference);

        await ApplyVerifyResultAsync(payment, result, currencyMatches: true, mismatchReason: "VerifiedAmountMismatch");
        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        await PublishObservedFailureAsync(payment);
        return PaymentAppService.Map(payment, _providerRegistry);
    }

    private async Task<PaymentDto> ReadCurrentAsync(Guid paymentId)
    {
        var payment = await _paymentRepository.FindAsync(paymentId, includeDetails: true)
            ?? throw new EntityNotFoundException(typeof(PaymentRequest), paymentId);
        return PaymentAppService.Map(payment, _providerRegistry);
    }

    public virtual async Task ProcessWebhookAsync(string providerKey, PaymentWebhookDto input)
    {
        var provider = _providerRegistry.GetProvider(providerKey);
        if (provider is not ISufiPaymentWebhookProvider webhookProvider)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidWebhook)
                .WithData("ProviderKey", providerKey);
        }

        List<GatewayConfig> gateways;
        using (DataFilter.Disable<IMultiTenant>())
        {
            gateways = await _gatewayRepository.GetActiveByProviderAsync(providerKey);
        }

        PaymentWebhookResult? verified = null;
        GatewayConfig? matchedGateway = null;
        foreach (var gateway in gateways)
        {
            PaymentAppService.EnsureEnvironmentAllowed(_providerRegistry, _providerRegistry.GetDescriptor(providerKey), gateway);
            PaymentWebhookResult candidate;
            try
            {
                candidate = await webhookProvider.VerifyWebhookAsync(new PaymentWebhookContext(
                    input.Body,
                    input.Headers,
                    gateway.Environment,
                    _parameterProtector.Unprotect(gateway.Parameters)));
            }
            catch
            {
                continue;
            }

            if (candidate.Succeeded && !candidate.GatewayReference.IsNullOrWhiteSpace())
            {
                verified = candidate;
                matchedGateway = gateway;
                break;
            }
        }

        if (verified == null || matchedGateway == null)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidWebhook)
                .WithData("ProviderKey", providerKey);
        }

        var payment = await _paymentRepository.FindByGatewayReferenceAsync(providerKey, verified.GatewayReference!);
        if (payment == null || payment.GatewayConfigId != matchedGateway.Id)
        {
            throw new EntityNotFoundException(typeof(PaymentRequest), verified.GatewayReference);
        }

        var webhookResult = verified;
        using (CurrentTenant.Change(payment.TenantId))
        {
            await _verificationLock.ExecuteAsync(
                payment.Id,
                () => ApplyWebhookAsync(payment.Id, webhookResult),
                () => Task.CompletedTask);
        }
    }

    private async Task ApplyWebhookAsync(Guid paymentId, PaymentWebhookResult verified)
    {
        var payment = await _paymentRepository.GetAsync(paymentId, includeDetails: true);
        if (PaymentVerificationLock.IsTerminal(payment.Status))
        {
            await PublishObservedFailureAsync(payment);
            return;
        }

        if (payment.Status == PaymentStatus.Redirected)
        {
            payment.BeginVerification();
        }
        else if (payment.Status != PaymentStatus.Verifying)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
                .WithData("Status", payment.Status);
        }

        if (!verified.EventId.IsNullOrWhiteSpace() && payment.HasProcessedWebhookEvent(verified.EventId!))
        {
            return;
        }

        payment.AddAttempt(
            _guidGenerator.Create(),
            PaymentAttemptType.Webhook,
            verified.Succeeded,
            "{}",
            PaymentAppService.SerializeResponse(verified.RawCode, verified.MessageKey, verified.VerifiedAmount),
            Clock.Now,
            verified.EventId ?? verified.RawCode,
            verified.ProviderReference);

        var currencyMatches = string.IsNullOrWhiteSpace(verified.CurrencyCode)
            || string.Equals(verified.CurrencyCode, payment.CurrencyCode, StringComparison.OrdinalIgnoreCase);
        var amountMatches = verified.VerifiedAmount == payment.Amount;
        var result = new PaymentVerifyResult(
            verified.Succeeded && currencyMatches && amountMatches,
            verified.VerifiedAmount,
            verified.ProviderReference,
            verified.RawCode,
            currencyMatches && amountMatches ? verified.MessageKey : "PaymentWebhookMismatch");
        await ApplyVerifyResultAsync(payment, result, currencyMatches, mismatchReason: "PaymentWebhookMismatch");
        await _paymentRepository.UpdateAsync(payment, autoSave: true);
        await PublishObservedFailureAsync(payment);
    }

    /// <summary>
    /// Tells in-process listeners that this callback observed a failed or expired
    /// payment, including a replay. The id is empty so this is not a second
    /// distributed event. The outbox event from <see cref="PaymentRequest.Fail"/>
    /// remains the one integration event.
    /// </summary>
    private Task PublishObservedFailureAsync(PaymentRequest payment)
    {
        if (payment.Status is not (PaymentStatus.Failed or PaymentStatus.Expired))
        {
            return Task.CompletedTask;
        }

        return _localEventBus.PublishAsync(new ETOs.PaymentFailedEto
        {
            Id = Guid.Empty,
            TenantId = payment.TenantId,
            OccurredAt = Clock.Now,
            PaymentRequestId = payment.Id,
            TrackingNumber = payment.TrackingNumber,
            Amount = payment.Amount,
            CurrencyCode = payment.CurrencyCode,
            ProviderKey = payment.ProviderKey,
            LinkedEntityType = payment.LinkedEntityType,
            LinkedEntityId = payment.LinkedEntityId,
            PayerUserId = payment.PayerUserId,
            FailureReason = payment.FailureReason ?? string.Empty,
            IsExpired = payment.Status == PaymentStatus.Expired
        });
    }

    private static bool IsVirtualReturnWithoutDecision(string providerKey, PaymentCallbackDto input)
    {
        if (!string.Equals(providerKey, AdminPaymentAppService.VirtualProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !input.Values.TryGetValue("Decision", out var decision) || decision.IsNullOrWhiteSpace();
    }

    private async Task ApplyVerifyResultAsync(
        PaymentRequest payment,
        PaymentVerifyResult result,
        bool currencyMatches,
        string mismatchReason)
    {
        if (result.Succeeded && result.VerifiedAmount == payment.Amount && currencyMatches)
        {
            if (await PaymentSettlement.HasDuplicateReferenceAsync(
                    _paymentRepository,
                    payment,
                    result.ProviderReference))
            {
                _logger.LogWarning(
                    "Rejected payment {PaymentId} because its authority or provider reference is already stored on another payment.",
                    payment.Id);
                payment.Fail(
                    SufiFinancePaymentsErrorCodes.DuplicateProviderReference,
                    _guidGenerator.Create(),
                    Clock.Now);
                return;
            }

            PaymentSettlement.ApplyEvidence(payment, result);
            payment.Complete(
                result.VerifiedAmount.Value,
                result.ProviderReference,
                _guidGenerator.Create(),
                Clock.Now);
            return;
        }

        var failureReason = !currencyMatches || (result.VerifiedAmount.HasValue && result.VerifiedAmount != payment.Amount)
            ? mismatchReason
            : result.MessageKey ?? "PaymentVerificationFailed";
        payment.Fail(failureReason, _guidGenerator.Create(), Clock.Now);
    }
}
