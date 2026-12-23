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
public class PaymentReconciliationCoordinator : ITransientDependency
{
    public const string HostAdminRole = "ADMIN";
    public const string ReconciliationLock = "SufiFinance:Payments:Reconcile";

    private readonly PaymentReconciliationSettingsReader _settings;
    private readonly IPaymentRequestRepository _payments;
    private readonly IGatewayConfigRepository _gateways;
    private readonly IRepository<PaymentReconciliationRun, Guid> _runs;
    private readonly ISufiPaymentProviderRegistry _providers;
    private readonly IGatewayParameterProtector _parameters;
    private readonly PaymentVerificationLock _verificationLock;
    private readonly ZarinPalRecoveryCoordinator _recovery;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly INotificationPublisher _notifications;
    private readonly IIdentityUserRepository _users;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringLocalizer<SufiFinanceResource> _localizer;

    public ILogger<PaymentReconciliationCoordinator> Logger { get; set; } =
        NullLogger<PaymentReconciliationCoordinator>.Instance;

    public PaymentReconciliationCoordinator(
        PaymentReconciliationSettingsReader settings,
        IPaymentRequestRepository payments,
        IGatewayConfigRepository gateways,
        IRepository<PaymentReconciliationRun, Guid> runs,
        ISufiPaymentProviderRegistry providers,
        IGatewayParameterProtector parameters,
        PaymentVerificationLock verificationLock,
        ZarinPalRecoveryCoordinator recovery,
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
        _recovery = recovery;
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
        var matches = new List<(Guid, string)>();
        foreach (var descriptor in _providers.GetDescriptors())
        {
            var gateways = await _gateways.GetActiveByProviderAsync(descriptor.Key);
            matches.AddRange(gateways.Select(gateway => (gateway.Id, gateway.Name)));
        }

        return matches;
    }

    public virtual async Task<IReadOnlyList<PaymentReconciliationRun>> ReconcileDueGatewaysAsync(
        CancellationToken cancellationToken = default)
    {
        var options = await _settings.GetAsync();
        var reportDay = ZarinPalRecoverySchedule.PreviousTehranDay(_clock.Now);
        if (!ZarinPalRecoverySchedule.IsReconciliationDue(_clock.Now, options.Hour, reportDay))
        {
            return [];
        }

        await using var handle = await _distributedLock.TryAcquireAsync(ReconciliationLock, options.LockWait, cancellationToken);
        if (handle == null)
        {
            return [];
        }

        var runs = new List<PaymentReconciliationRun>();
        foreach (var gateway in await ActiveGatewaysAsync())
        {
            runs.Add(await ReconcileAsync(gateway.Id, reportDay, uploadedRows: null, cancellationToken));
        }

        return runs;
    }

    public virtual async Task<PaymentReconciliationRun> ReconcileAsync(
        Guid gatewayId,
        string reportDay,
        IReadOnlyList<PaymentReportTransaction>? uploadedRows,
        CancellationToken cancellationToken = default)
    {
        reportDay = PaymentReconciliationRun.CheckReportDay(reportDay);
        var gateway = await _gateways.GetAsync(gatewayId, cancellationToken: cancellationToken);
        using (_currentTenant.Change(gateway.TenantId))
        {
            return await ReconcileInTenantAsync(gateway, reportDay, uploadedRows, cancellationToken);
        }
    }

    private async Task<PaymentReconciliationRun> ReconcileInTenantAsync(
        GatewayConfig gateway,
        string reportDay,
        IReadOnlyList<PaymentReportTransaction>? uploadedRows,
        CancellationToken cancellationToken)
    {
        var options = await _settings.GetAsync();
        var provider = _providers.GetProvider(gateway.ProviderKey);
        var existing = await FindRunAsync(gateway.Id, reportDay, cancellationToken);
        IReadOnlyList<PaymentReportTransaction> rows;
        var source = uploadedRows == null ? PaymentReportSource.Api : PaymentReportSource.Csv;
        if (uploadedRows != null)
        {
            rows = NormalizeRows(provider, uploadedRows);
        }
        else if (provider is IPaymentReportGateway reportGateway)
        {
            PaymentAppService.EnsureEnvironmentAllowed(_providers, _providers.GetDescriptor(gateway.ProviderKey), gateway);
            var window = ZarinPalRecoverySchedule.DayWindow(reportDay);
            var pull = await reportGateway.ListTransactionsAsync(
                gateway.Environment,
                _parameters.Unprotect(gateway.Parameters),
                window.From,
                window.To,
                options.ReportPageSize,
                options.ReportMaxPages,
                cancellationToken);
            if (!pull.Available)
            {
                if (existing is { Status: PaymentReconciliationStatus.AwaitingUpload, AlertSent: true })
                {
                    return existing;
                }

                var waiting = existing ?? NewRun(gateway, reportDay);
                waiting.Replace(PaymentReportSource.Api, PaymentReconciliationStatus.AwaitingUpload, pull.UnavailableReason, []);
                await SaveRunAsync(waiting, existing == null, cancellationToken);
                if (await AlertMissingReportAsync(gateway, waiting))
                {
                    waiting.MarkAlerted();
                    await _runs.UpdateAsync(waiting, autoSave: true, cancellationToken);
                }

                return waiting;
            }

            rows = NormalizeRows(provider, pull.Transactions);
        }
        else
        {
            if (existing is { Status: PaymentReconciliationStatus.AwaitingUpload, AlertSent: true })
            {
                return existing;
            }

            var waiting = existing ?? NewRun(gateway, reportDay);
            waiting.Replace(PaymentReportSource.Api, PaymentReconciliationStatus.AwaitingUpload, "ReportApiUnavailable", []);
            await SaveRunAsync(waiting, existing == null, cancellationToken);
            if (await AlertMissingReportAsync(gateway, waiting))
            {
                waiting.MarkAlerted();
                await _runs.UpdateAsync(waiting, autoSave: true, cancellationToken);
            }

            return waiting;
        }

        var ledger = await LoadLedgerAsync(gateway, reportDay, rows, cancellationToken);
        var drafts = PaymentReconciliationMatcher.Match(rows, ledger).ToList();
        await RecoverProviderOnlyAsync(gateway, drafts, cancellationToken);
        var run = existing ?? NewRun(gateway, reportDay);
        run.Replace(
            source,
            PaymentReconciliationStatus.Completed,
            failureReason: null,
            drafts.Select(draft => new PaymentReconciliationItem(
                _guids.Create(),
                draft.Bucket,
                draft.GatewayReference,
                draft.ReferenceId,
                draft.ProviderAmount,
                draft.OurAmount,
                draft.CurrencyCode,
                draft.PaymentRequestId,
                draft.Note)));
        await SaveRunAsync(run, existing == null, cancellationToken);
        if (run.HasDifference)
        {
            if (await AlertDifferencesAsync(gateway, run))
            {
                run.MarkAlerted();
                await _runs.UpdateAsync(run, autoSave: true, cancellationToken);
            }
        }

        return run;
    }

    private static IReadOnlyList<PaymentReportTransaction> NormalizeRows(
        ISufiPaymentProvider provider,
        IReadOnlyList<PaymentReportTransaction> rows)
    {
        if (provider is not IZarinPalRecoveryGateway)
        {
            return rows;
        }

        return rows.Select(row => row.CurrencyCode.IsNullOrWhiteSpace()
            ? row with { CurrencyCode = "IRR" }
            : row).ToList();
    }

    private async Task<List<GatewayConfig>> ActiveGatewaysAsync()
    {
        var matches = new List<GatewayConfig>();
        foreach (var descriptor in _providers.GetDescriptors())
        {
            matches.AddRange(await _gateways.GetActiveByProviderAsync(descriptor.Key));
        }

        return matches;
    }

    private async Task<List<PaymentLedgerPayment>> LoadLedgerAsync(
        GatewayConfig gateway,
        string reportDay,
        IReadOnlyList<PaymentReportTransaction> rows,
        CancellationToken cancellationToken)
    {
        var gatewayReferences = rows
            .Select(row => row.GatewayReference)
            .Where(reference => !reference.IsNullOrWhiteSpace())
            .ToHashSet(StringComparer.Ordinal);
        var references = rows
            .Select(row => row.ProviderReference)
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
                var inReport = (!payment.GatewayReference.IsNullOrWhiteSpace() && gatewayReferences.Contains(payment.GatewayReference!))
                    || (!payment.ProviderReference.IsNullOrWhiteSpace() && references.Contains(payment.ProviderReference!));
                return onDay || inReport;
            })
            .Select(payment => new PaymentLedgerPayment(
                payment.Id,
                payment.GatewayReference,
                payment.ProviderReference,
                payment.Amount,
                payment.CurrencyCode,
                payment.Status,
                SettledAt(payment)))
            .ToList();
    }

    private async Task RecoverProviderOnlyAsync(
        GatewayConfig gateway,
        List<PaymentReconciliationDraft> drafts,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];
            if (draft.Bucket != PaymentReconciliationBucket.ProviderOnly || draft.GatewayReference.IsNullOrWhiteSpace())
            {
                continue;
            }

            var payment = await _payments.FindByGatewayReferenceAsync(gateway.ProviderKey, draft.GatewayReference!, cancellationToken);
            if (payment == null || payment.GatewayConfigId != gateway.Id || PaymentVerificationLock.IsTerminal(payment.Status))
            {
                continue;
            }

            var recovered = false;
            await _verificationLock.ExecuteAsync(
                payment.Id,
                async () =>
                {
                    await _recovery.RecoverOpenPaymentAsync(payment.Id, cancellationToken);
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
            drafts[index] = new PaymentReconciliationDraft(
                PaymentReconciliationBucket.Matched,
                draft.GatewayReference,
                completed.ProviderReference ?? draft.ReferenceId,
                draft.ProviderAmount,
                completed.Amount,
                completed.CurrencyCode,
                completed.Id,
                null);
        }
    }

    private static DateTime SettledAt(PaymentRequest payment)
        => payment.LastModificationTime ?? payment.CreationTime;

    private PaymentReconciliationRun NewRun(GatewayConfig gateway, string reportDay)
        => new(_guids.Create(), gateway.TenantId, gateway.Id, reportDay);

    private async Task<PaymentReconciliationRun?> FindRunAsync(Guid gatewayId, string reportDay, CancellationToken cancellationToken)
    {
        var query = await _runs.WithDetailsAsync();
        return await _asyncExecuter.FirstOrDefaultAsync(
            query.Where(run => run.GatewayConfigId == gatewayId && run.ReportDay == reportDay),
            cancellationToken);
    }

    private async Task SaveRunAsync(PaymentReconciliationRun run, bool insert, CancellationToken cancellationToken)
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

    private async Task<bool> AlertDifferencesAsync(GatewayConfig gateway, PaymentReconciliationRun run)
    {
        var body = Text(
            "Payments:Reconciliation:AlertBody",
            "Gateway {0}, day {1}: matched {2}, provider only {3}, ours only {4}, amount mismatch {5}.",
            gateway.Name,
            run.ReportDay,
            run.MatchedCount,
            run.ProviderOnlyCount,
            run.OursOnlyCount,
            run.AmountMismatchCount);
        return await AlertAsync(
            Text("Payments:Reconciliation:AlertTitle", "Payment reconciliation found a difference"),
            body,
            run.OursOnlyCount > 0 || run.AmountMismatchCount > 0
                ? NotificationSeverity.Error
                : NotificationSeverity.Warning);
    }

    private Task<bool> AlertMissingReportAsync(GatewayConfig gateway, PaymentReconciliationRun run)
    {
        return AlertAsync(
            Text("Payments:Reconciliation:ReportMissingTitle", "Payment reconciliation is waiting for a report"),
            Text(
                "Payments:Reconciliation:ReportMissingBody",
                "Gateway {0}, day {1} has no provider report ({2}). Upload a CSV.",
                gateway.Name,
                run.ReportDay,
                run.FailureReason ?? string.Empty),
            NotificationSeverity.Warning);
    }

    private async Task<bool> AlertAsync(string title, string body, NotificationSeverity severity)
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
                    Logger.LogWarning("Payment reconciliation has no host admin to alert.");
                    return false;
                }

                await _notifications.PublishAsync(new NotificationEnvelope
                {
                    Source = "SufiFinance",
                    Category = "Finance",
                    Channels = NotificationChannels.InApp | NotificationChannels.Email,
                    Severity = severity,
                    InboxTitle = title,
                    InboxBody = body,
                    Url = "/panel/admin/finance/payments/reconciliation",
                    Recipients = recipients
                });
                return true;
            }
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Payment reconciliation alert failed.");
            return false;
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
