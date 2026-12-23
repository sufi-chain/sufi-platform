using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[UnitOfWork]
public class ZarinPalRecoveryCoordinator : ITransientDependency
{
    public const string InquiryLock = "SufiFinance:ZarinPalRecovery:Inquiry";

    private readonly ZarinPalRecoverySettingsReader _settings;
    private readonly IPaymentRequestRepository _payments;
    private readonly IGatewayConfigRepository _gateways;
    private readonly ISufiPaymentProviderRegistry _providers;
    private readonly IGatewayParameterProtector _parameters;
    private readonly PaymentVerificationLock _verificationLock;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly ICurrentTenant _currentTenant;

    public ILogger<ZarinPalRecoveryCoordinator> Logger { get; set; } =
        NullLogger<ZarinPalRecoveryCoordinator>.Instance;

    public ZarinPalRecoveryCoordinator(
        ZarinPalRecoverySettingsReader settings,
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways,
        ISufiPaymentProviderRegistry providers,
        IGatewayParameterProtector parameters,
        PaymentVerificationLock verificationLock,
        IAbpDistributedLock distributedLock,
        IGuidGenerator guids,
        IClock clock,
        IAsyncQueryableExecuter asyncExecuter,
        ICurrentTenant currentTenant)
    {
        _settings = settings;
        _payments = payments;
        _gateways = gateways;
        _providers = providers;
        _parameters = parameters;
        _verificationLock = verificationLock;
        _distributedLock = distributedLock;
        _guids = guids;
        _clock = clock;
        _asyncExecuter = asyncExecuter;
        _currentTenant = currentTenant;
    }

    public virtual async Task RetryVerifyingAsync(CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        var threshold = _clock.Now.AddMinutes(-options.VerifyRetryIdleMinutes);
        var query = await _payments.WithDetailsAsync();
        var candidates = await _asyncExecuter.ToListAsync(query
            .Where(payment => payment.Status == PaymentStatus.Verifying)
            .Where(payment => payment.LastModificationTime == null || payment.LastModificationTime <= threshold)
            .OrderBy(payment => payment.LastModificationTime)
            .Take(100), cancellationToken);

        foreach (var candidate in candidates)
        {
            try
            {
                using (_currentTenant.Change(candidate.TenantId))
                {
                    await _verificationLock.ExecuteAsync(
                        candidate.Id,
                        () => RetryOneAsync(candidate.Id, options, cancellationToken),
                        () => Task.CompletedTask,
                        cancellationToken);
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Payment verification retry failed for payment {PaymentRequestId}", candidate.Id);
            }
        }
    }

    public virtual async Task InquireAsync(CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        if (!options.Enabled)
        {
            return;
        }

        await using var handle = await _distributedLock.TryAcquireAsync(InquiryLock, options.LockWait, cancellationToken);
        if (handle == null)
        {
            return;
        }

        foreach (var (gateway, recovery, _) in await ActiveGatewaysAsync())
        {
            ZarinPalUnverifiedInquiry inquiry;
            try
            {
                PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(gateway.ProviderKey), gateway);
                inquiry = await recovery.ListUnverifiedAsync(
                    gateway.Environment,
                    _parameters.Unprotect(gateway.Parameters),
                    cancellationToken);
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "ZarinPal unverified inquiry failed for gateway {GatewayId}", gateway.Id);
                continue;
            }

            if (!inquiry.Succeeded)
            {
                Logger.LogInformation("ZarinPal unverified inquiry for gateway {GatewayId} returned code {Code}", gateway.Id, inquiry.Code);
                continue;
            }

            foreach (var authority in inquiry.Authorities)
            {
                var payment = await _payments.FindByGatewayReferenceAsync(gateway.ProviderKey, authority.Authority, cancellationToken);
                if (payment == null || payment.GatewayConfigId != gateway.Id || PaymentVerificationLock.IsTerminal(payment.Status))
                {
                    continue;
                }

                try
                {
                    using (_currentTenant.Change(payment.TenantId))
                    {
                        await _verificationLock.ExecuteAsync(
                            payment.Id,
                            () => RecoverOneAsync(payment.Id, cancellationToken),
                            () => Task.CompletedTask,
                            cancellationToken);
                    }
                }
                catch (Exception exception)
                {
                    Logger.LogWarning(exception, "ZarinPal inquiry could not verify payment {PaymentRequestId}", payment.Id);
                }
            }
        }
    }

    public virtual async Task ExpireDueAsync(CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        var query = await _payments.WithDetailsAsync();
        var expired = await _asyncExecuter.ToListAsync(query
            .Where(payment => payment.Status == PaymentStatus.Redirected && payment.ExpiresAt <= _clock.Now)
            .OrderBy(payment => payment.ExpiresAt)
            .Take(200), cancellationToken);

        foreach (var payment in expired)
        {
            try
            {
                using (_currentTenant.Change(payment.TenantId))
                {
                    if (options.Enabled)
                    {
                        await _verificationLock.ExecuteAsync(
                            payment.Id,
                            () => ExpireOneAsync(payment.Id, options, cancellationToken),
                            () => Task.CompletedTask,
                            cancellationToken);
                    }
                    else
                    {
                        payment.MarkExpired(_guids.Create(), _clock.Now);
                        await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
                    }
                }
            }
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Payment expiry failed for payment {PaymentRequestId}", payment.Id);
            }
        }
    }

    public virtual Task RecoverOpenPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
        => RecoverOneAsync(paymentId, cancellationToken);

    private async Task RetryOneAsync(Guid paymentId, ZarinPalRecoveryOptions options, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetAsync(paymentId, includeDetails: true, cancellationToken: cancellationToken);
        if (PaymentVerificationLock.IsTerminal(payment.Status) || payment.Status != PaymentStatus.Verifying)
        {
            return;
        }

        var verifyAttempts = payment.Attempts.Count(attempt => attempt.Type == PaymentAttemptType.Verify);
        if (verifyAttempts >= options.MaximumVerifyAttempts)
        {
            payment.Fail("PaymentVerificationRetryExhausted", _guids.Create(), _clock.Now);
            await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
            return;
        }

        var gateway = await _gateways.GetAsync(payment.GatewayConfigId, cancellationToken: cancellationToken);
        var provider = _providers.GetProvider(payment.ProviderKey);
        PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(payment.ProviderKey), gateway);
        var context = CallbackContext(payment, gateway);
        PaymentVerifyResult result;
        if (options.Enabled && provider is IPaymentServerReverify reverify)
        {
            result = await reverify.VerifyWithoutCallbackAsync(context, cancellationToken);
        }
        else
        {
            result = await provider.VerifyAsync(context, cancellationToken);
        }

        ApplyAttempt(payment, result);
        await ApplySuccessOrMismatchAsync(payment, result);
        await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
    }

    private async Task RecoverOneAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetAsync(paymentId, includeDetails: true, cancellationToken: cancellationToken);
        if (PaymentVerificationLock.IsTerminal(payment.Status))
        {
            return;
        }

        if (payment.Status is not (PaymentStatus.Redirected or PaymentStatus.Verifying))
        {
            return;
        }

        var gateway = await _gateways.GetAsync(payment.GatewayConfigId, cancellationToken: cancellationToken);
        var provider = _providers.GetProvider(payment.ProviderKey);
        if (provider is not IPaymentServerReverify reverify)
        {
            return;
        }

        PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(payment.ProviderKey), gateway);
        var result = await reverify.VerifyWithoutCallbackAsync(CallbackContext(payment, gateway), cancellationToken);
        var wasRedirected = payment.Status == PaymentStatus.Redirected;
        ApplyAttempt(payment, result);
        if (result.Succeeded && result.VerifiedAmount == payment.Amount)
        {
            if (wasRedirected)
            {
                payment.BeginVerification();
            }

            await ApplySuccessOrMismatchAsync(payment, result);
        }

        await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
    }

    private async Task ExpireOneAsync(Guid paymentId, ZarinPalRecoveryOptions options, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetAsync(paymentId, includeDetails: true, cancellationToken: cancellationToken);
        if (payment.Status != PaymentStatus.Redirected)
        {
            return;
        }

        var gateway = await _gateways.GetAsync(payment.GatewayConfigId, cancellationToken: cancellationToken);
        var provider = _providers.GetProvider(payment.ProviderKey);
        if (provider is not IPaymentServerReverify reverify)
        {
            payment.MarkExpired(_guids.Create(), _clock.Now);
            await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
            return;
        }

        var priorFailures = payment.Attempts.Count(attempt => attempt.Type == PaymentAttemptType.Verify && !attempt.Succeeded);
        try
        {
            PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(payment.ProviderKey), gateway);
            var result = await reverify.VerifyWithoutCallbackAsync(CallbackContext(payment, gateway), cancellationToken);
            ApplyAttempt(payment, result);
            if (result.Succeeded && result.VerifiedAmount == payment.Amount)
            {
                payment.BeginVerification();
                await ApplySuccessOrMismatchAsync(payment, result);
            }
            else
            {
                payment.MarkExpired(_guids.Create(), _clock.Now);
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "ZarinPal re-verify before expiry failed for payment {PaymentRequestId}", payment.Id);
            ApplyAttempt(payment, new PaymentVerifyResult(false, null, null, "TRANSPORT", "Payments:Provider:ZarinPal:Error:TRANSPORT"));
            if (priorFailures + 1 >= options.ExpiryReverifyAttempts)
            {
                payment.MarkExpired(_guids.Create(), _clock.Now);
            }
        }

        await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
    }

    private async Task ApplySuccessOrMismatchAsync(PaymentRequest payment, PaymentVerifyResult result)
    {
        if (payment.Status != PaymentStatus.Verifying)
        {
            return;
        }

        if (result.Succeeded && result.VerifiedAmount == payment.Amount)
        {
            if (await PaymentSettlement.HasDuplicateReferenceAsync(_payments, payment, result.ProviderReference))
            {
                Logger.LogWarning(
                    "Rejected payment {PaymentId} because its authority or provider reference is already stored on another payment.",
                    payment.Id);
                payment.Fail(SufiFinancePaymentsErrorCodes.DuplicateProviderReference, _guids.Create(), _clock.Now);
            }
            else
            {
                PaymentSettlement.ApplyEvidence(payment, result);
                payment.Complete(result.VerifiedAmount.Value, result.ProviderReference, _guids.Create(), _clock.Now);
            }
        }
        else if (result.VerifiedAmount.HasValue && result.VerifiedAmount != payment.Amount)
        {
            payment.Fail("VerifiedAmountMismatch", _guids.Create(), _clock.Now);
        }
    }

    private void ApplyAttempt(PaymentRequest payment, PaymentVerifyResult result)
    {
        payment.AddAttempt(
            _guids.Create(),
            PaymentAttemptType.Verify,
            result.Succeeded,
            "{}",
            PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount),
            _clock.Now,
            result.RawCode,
            result.ProviderReference);
    }

    private PaymentCallbackContext CallbackContext(PaymentRequest payment, GatewayConfig gateway)
    {
        return new PaymentCallbackContext(
            payment.Id,
            payment.TrackingNumber,
            payment.Amount,
            payment.CurrencyCode,
            payment.GatewayReference,
            gateway.Environment,
            _parameters.Unprotect(gateway.Parameters),
            new Dictionary<string, string>());
    }

    private async Task<List<(GatewayConfig Gateway, IZarinPalRecoveryGateway Recovery, IPaymentServerReverify Reverify)>> ActiveGatewaysAsync()
    {
        var matches = new List<(GatewayConfig, IZarinPalRecoveryGateway, IPaymentServerReverify)>();
        foreach (var descriptor in _providers.GetDescriptors())
        {
            var provider = _providers.GetProvider(descriptor.Key);
            if (provider is not IZarinPalRecoveryGateway recovery || provider is not IPaymentServerReverify reverify)
            {
                continue;
            }

            var gateways = await _gateways.GetActiveByProviderAsync(descriptor.Key);
            matches.AddRange(gateways.Select(gateway => (gateway, recovery, reverify)));
        }

        return matches;
    }
}
