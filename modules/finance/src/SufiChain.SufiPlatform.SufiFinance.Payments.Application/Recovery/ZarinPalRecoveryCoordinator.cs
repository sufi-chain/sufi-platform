using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiFinance.Localization;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[UnitOfWork]
public class ZarinPalRecoveryCoordinator : ITransientDependency
{
    public const string HostAdminRole = "ADMIN";
    public const string InquiryLock = "SufiFinance:ZarinPalRecovery:Inquiry";
    public const string ReconciliationLock = "SufiFinance:ZarinPalRecovery:Reconcile";

    private readonly ZarinPalRecoverySettingsReader _settings;
    private readonly IPaymentRequestRepository _payments;
    private readonly IGatewayConfigRepository _gateways;
    private readonly IRepository<ZarinPalReconciliationRun, Guid> _runs;
    private readonly ISufiPaymentProviderRegistry _providers;
    private readonly IGatewayParameterProtector _parameters;
    private readonly PaymentVerificationLock _verificationLock;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly INotificationPublisher _notifications;
    private readonly IIdentityUserRepository _users;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringLocalizer<SufiFinanceResource> _localizer;

    public ILogger<ZarinPalRecoveryCoordinator> Logger { get; set; } =
        NullLogger<ZarinPalRecoveryCoordinator>.Instance;

    public ZarinPalRecoveryCoordinator(
        ZarinPalRecoverySettingsReader settings,
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways,
        IRepository<ZarinPalReconciliationRun, Guid> runs,
        ISufiPaymentProviderRegistry providers,
        IGatewayParameterProtector parameters,
        PaymentVerificationLock verificationLock,
        IAbpDistributedLock distributedLock,
        IGuidGenerator guids,
        IClock clock,
        IAsyncQueryableExecuter asyncExecuter,
        INotificationPublisher notifications,
        IIdentityUserRepository users,
        ICurrentTenant currentTenant,
        IStringLocalizer<SufiFinanceResource> localizer)
    {
        _settings = settings;
        _payments = payments;
        _gateways = gateways;
        _runs = runs;
        _providers = providers;
        _parameters = parameters;
        _verificationLock = verificationLock;
        _distributedLock = distributedLock;
        _guids = guids;
        _clock = clock;
        _asyncExecuter = asyncExecuter;
        _notifications = notifications;
        _users = users;
        _currentTenant = currentTenant;
        _localizer = localizer;
    }

    public virtual async Task<IReadOnlyList<(Guid Id, string Name)>> ListGatewaysAsync()
    {
        var gateways = await ActiveGatewaysAsync();
        return gateways.Select(item => (item.Gateway.Id, item.Gateway.Name)).ToList();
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
                await _verificationLock.ExecuteAsync(
                    candidate.Id,
                    () => RetryOneAsync(candidate.Id, options, cancellationToken),
                    () => Task.CompletedTask,
                    cancellationToken);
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
                    await _verificationLock.ExecuteAsync(
                        payment.Id,
                        () => RecoverOneAsync(payment.Id, cancellationToken),
                        () => Task.CompletedTask,
                        cancellationToken);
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
            catch (Exception exception)
            {
                Logger.LogWarning(exception, "Payment expiry failed for payment {PaymentRequestId}", payment.Id);
            }
        }
    }

    public virtual async Task<IReadOnlyList<ZarinPalReconciliationRun>> ReconcileDueGatewaysAsync(CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        if (!options.Enabled)
        {
            return [];
        }

        var reportDay = ZarinPalRecoverySchedule.PreviousTehranDay(_clock.Now);
        if (!ZarinPalRecoverySchedule.IsReconciliationDue(_clock.Now, options.ReconciliationHour, reportDay))
        {
            return [];
        }

        await using var handle = await _distributedLock.TryAcquireAsync(ReconciliationLock, options.LockWait, cancellationToken);
        if (handle == null)
        {
            return [];
        }

        var runs = new List<ZarinPalReconciliationRun>();
        foreach (var (gateway, _, _) in await ActiveGatewaysAsync())
        {
            runs.Add(await ReconcileAsync(gateway.Id, reportDay, uploadedRows: null, cancellationToken));
        }

        return runs;
    }

    public virtual async Task<ZarinPalReconciliationRun> ReconcileAsync(
        Guid gatewayId,
        string reportDay,
        IReadOnlyList<ZarinPalReportTransaction>? uploadedRows,
        CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        if (!options.Enabled)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ZarinPalRecoveryDisabled);
        }

        reportDay = ZarinPalReconciliationRun.CheckReportDay(reportDay);
        var gateway = await _gateways.GetAsync(gatewayId, cancellationToken: cancellationToken);
        var provider = _providers.GetProvider(gateway.ProviderKey);
        if (provider is not IZarinPalRecoveryGateway recovery || provider is not IPaymentServerReverify)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.UnknownProvider)
                .WithData("ProviderKey", gateway.ProviderKey);
        }

        var existing = await FindRunAsync(gateway.Id, reportDay, cancellationToken);
        IReadOnlyList<ZarinPalReportTransaction> rows;
        var source = uploadedRows == null ? ZarinPalReportSource.Api : ZarinPalReportSource.Csv;
        if (uploadedRows != null)
        {
            rows = uploadedRows;
        }
        else
        {
            PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(gateway.ProviderKey), gateway);
            var window = ZarinPalRecoverySchedule.DayWindow(reportDay);
            var pull = await recovery.ListTransactionsAsync(
                gateway.Environment,
                _parameters.Unprotect(gateway.Parameters),
                window.From,
                window.To,
                options.ReportPageSize,
                options.ReportMaxPages,
                cancellationToken);
            if (!pull.Available)
            {
                if (existing is { Status: ZarinPalReconciliationStatus.AwaitingUpload, AlertSent: true })
                {
                    return existing;
                }

                var waiting = existing ?? NewRun(gateway, reportDay);
                waiting.Replace(ZarinPalReportSource.Api, ZarinPalReconciliationStatus.AwaitingUpload, pull.UnavailableReason, []);
                await SaveRunAsync(waiting, existing == null, cancellationToken);
                await AlertMissingReportAsync(gateway, waiting);
                waiting.MarkAlerted();
                await _runs.UpdateAsync(waiting, autoSave: true, cancellationToken);
                return waiting;
            }

            rows = pull.Transactions;
        }

        var ledger = await LoadLedgerAsync(gateway, recovery, reportDay, rows, cancellationToken);
        var drafts = ZarinPalReconciliationMatcher.Match(rows, ledger, recovery.ToRials).ToList();
        await RecoverZarinPalOnlyAsync(gateway, drafts, cancellationToken);
        var run = existing ?? NewRun(gateway, reportDay);
        run.Replace(
            source,
            ZarinPalReconciliationStatus.Completed,
            failureReason: null,
            drafts.Select(draft => new ZarinPalReconciliationItem(
                _guids.Create(),
                draft.Bucket,
                draft.Authority,
                draft.ReferenceId,
                draft.AmountRials,
                draft.OurAmount,
                draft.CurrencyCode,
                draft.PaymentRequestId,
                draft.Note)));
        await SaveRunAsync(run, existing == null, cancellationToken);
        if (run.HasDifference)
        {
            await AlertDifferencesAsync(gateway, run);
            run.MarkAlerted();
            await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        }

        return run;
    }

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

    private async Task<List<ZarinPalLedgerPayment>> LoadLedgerAsync(
        GatewayConfig gateway,
        IZarinPalRecoveryGateway recovery,
        string reportDay,
        IReadOnlyList<ZarinPalReportTransaction> rows,
        CancellationToken cancellationToken)
    {
        var authorities = rows
            .Select(row => row.Authority)
            .Where(authority => !authority.IsNullOrWhiteSpace())
            .ToHashSet(StringComparer.Ordinal);
        var references = rows
            .Select(row => row.ReferenceId)
            .Where(reference => !reference.IsNullOrWhiteSpace())
            .ToHashSet(StringComparer.Ordinal);
        var query = await _payments.GetQueryableAsync();
        var payments = await _asyncExecuter.ToListAsync(query.Where(payment =>
            payment.GatewayConfigId == gateway.Id
            && (payment.Status == PaymentStatus.Completed
                || payment.Status == PaymentStatus.Refunded
                || payment.Status == PaymentStatus.RefundRequested)), cancellationToken);

        return payments
            .Where(payment =>
            {
                var onDay = ZarinPalRecoverySchedule.TehranDay(SettledAt(payment)) == reportDay;
                var inReport = (!payment.GatewayReference.IsNullOrWhiteSpace() && authorities.Contains(payment.GatewayReference!))
                    || (!payment.ProviderReference.IsNullOrWhiteSpace() && references.Contains(payment.ProviderReference!));
                return onDay || inReport;
            })
            .Select(payment => new ZarinPalLedgerPayment(
                payment.Id,
                payment.GatewayReference,
                payment.ProviderReference,
                payment.Amount,
                payment.CurrencyCode,
                payment.Status,
                SettledAt(payment)))
            .ToList();
    }

    private async Task RecoverZarinPalOnlyAsync(
        GatewayConfig gateway,
        List<ZarinPalReconciliationDraft> drafts,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];
            if (draft.Bucket != ZarinPalReconciliationBucket.ZarinPalOnly || draft.Authority.IsNullOrWhiteSpace())
            {
                continue;
            }

            var payment = await _payments.FindByGatewayReferenceAsync(gateway.ProviderKey, draft.Authority!, cancellationToken);
            if (payment == null || payment.GatewayConfigId != gateway.Id || PaymentVerificationLock.IsTerminal(payment.Status))
            {
                continue;
            }

            var recovered = false;
            await _verificationLock.ExecuteAsync(
                payment.Id,
                async () =>
                {
                    await RecoverOneAsync(payment.Id, cancellationToken);
                    var current = await _payments.GetAsync(payment.Id, cancellationToken: cancellationToken);
                    recovered = current.Status == PaymentStatus.Completed;
                },
                () => Task.CompletedTask,
                cancellationToken);
            if (!recovered)
            {
                continue;
            }

            var completed = await _payments.GetAsync(payment.Id, cancellationToken: cancellationToken);
            drafts[index] = new ZarinPalReconciliationDraft(
                ZarinPalReconciliationBucket.Matched,
                draft.Authority,
                completed.ProviderReference ?? draft.ReferenceId,
                draft.AmountRials,
                completed.Amount,
                completed.CurrencyCode,
                completed.Id,
                null);
        }
    }

    private static DateTime SettledAt(PaymentRequest payment)
        => payment.LastModificationTime ?? payment.CreationTime;

    private ZarinPalReconciliationRun NewRun(GatewayConfig gateway, string reportDay)
        => new(_guids.Create(), gateway.TenantId, gateway.Id, reportDay);

    private async Task<ZarinPalReconciliationRun?> FindRunAsync(Guid gatewayId, string reportDay, CancellationToken cancellationToken)
    {
        var query = await _runs.WithDetailsAsync();
        return await _asyncExecuter.FirstOrDefaultAsync(
            query.Where(run => run.GatewayConfigId == gatewayId && run.ReportDay == reportDay),
            cancellationToken);
    }

    private async Task SaveRunAsync(ZarinPalReconciliationRun run, bool insert, CancellationToken cancellationToken)
    {
        if (insert)
        {
            await _runs.InsertAsync(run, autoSave: true, cancellationToken);
        }
        else
        {
            await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
        }
    }

    private async Task AlertDifferencesAsync(GatewayConfig gateway, ZarinPalReconciliationRun run)
    {
        var body = Text(
            "Payments:ZarinPalRecovery:AlertBody",
            "Gateway {0}, day {1}: matched {2}, ZarinPal only {3}, ours only {4}, amount mismatch {5}.",
            gateway.Name,
            run.ReportDay,
            run.MatchedCount,
            run.ZarinPalOnlyCount,
            run.OursOnlyCount,
            run.AmountMismatchCount);
        await AlertAsync(
            Text("Payments:ZarinPalRecovery:AlertTitle", "ZarinPal reconciliation found a difference"),
            body,
            run.OursOnlyCount > 0 || run.AmountMismatchCount > 0
                ? NotificationSeverity.Error
                : NotificationSeverity.Warning);
    }

    private Task AlertMissingReportAsync(GatewayConfig gateway, ZarinPalReconciliationRun run)
    {
        return AlertAsync(
            Text("Payments:ZarinPalRecovery:ReportMissingTitle", "ZarinPal reconciliation is waiting for a report"),
            Text(
                "Payments:ZarinPalRecovery:ReportMissingBody",
                "Gateway {0}, day {1} has no ZarinPal report ({2}). Upload the panel CSV.",
                gateway.Name,
                run.ReportDay,
                run.FailureReason ?? string.Empty),
            NotificationSeverity.Warning);
    }

    private async Task AlertAsync(string title, string body, NotificationSeverity severity)
    {
        try
        {
            using (_currentTenant.Change(null))
            {
                var admins = await _users.GetListByNormalizedRoleNameAsync(HostAdminRole) ?? [];
                var recipients = admins.Where(user => user.IsActive).Select(user => new NotificationRecipient
                {
                    UserId = user.Id,
                    Email = user.Email,
                    DisplayName = user.UserName
                }).ToList();
                if (recipients.Count == 0)
                {
                    Logger.LogWarning("ZarinPal reconciliation has no host admin to alert.");
                    return;
                }

                await _notifications.PublishAsync(new NotificationEnvelope
                {
                    Source = "SufiFinance",
                    Category = "Finance",
                    Channels = NotificationChannels.InApp | NotificationChannels.Email,
                    Severity = severity,
                    InboxTitle = title,
                    InboxBody = body,
                    Url = "/panel/admin/finance/payments/zarinpal-reconciliation",
                    Recipients = recipients
                });
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "ZarinPal reconciliation alert failed.");
        }
    }

    private string Text(string key, string fallback, params object[] args)
    {
        var localized = args.Length == 0 ? _localizer[key] : _localizer[key, args];
        if (!localized.ResourceNotFound)
        {
            return localized.Value;
        }

        return args.Length == 0
            ? fallback
            : string.Format(CultureInfo.InvariantCulture, fallback, args);
    }
}
