using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.Calendar.Availability;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;

namespace SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Workers;

/// <summary>
/// Periodic SLA scanner. For each active ticket with due dates it computes consumed
/// working time on the policy calendar (clock frozen while paused), transitions
/// OnTrack → AtRisk → Breached, and publishes <see cref="SlaAtRiskEto"/> /
/// <see cref="SlaBreachedEto"/> idempotently (only on status change). Periodic
/// breach reminders are a Final-goal item (Phase 18).
/// </summary>
public class SlaScannerWorker : AsyncPeriodicBackgroundWorkerBase
{
    private const string TicketingFeature = "SufiHelpDesk.Ticketing";

    public SlaScannerWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 5 * 60 * 1000; // 5 minutes; host can override
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var serviceProvider = workerContext.ServiceProvider;
        var featureChecker = serviceProvider.GetRequiredService<IFeatureChecker>();

        if (!await featureChecker.IsEnabledAsync(TicketingFeature))
        {
            return;
        }

        var logger = serviceProvider.GetRequiredService<ILogger<SlaScannerWorker>>();
        var unitOfWorkManager = serviceProvider.GetRequiredService<IUnitOfWorkManager>();

        try
        {
            using var unitOfWork = unitOfWorkManager.Begin();
            var ticketRepository = serviceProvider.GetRequiredService<ITicketRepository>();
            var policyRepository = serviceProvider.GetRequiredService<ISlaPolicyRepository>();
            var availabilityService = serviceProvider.GetRequiredService<IAvailabilityCalendarService>();
            var distributedEventBus = serviceProvider.GetRequiredService<IDistributedEventBus>();
            var clock = serviceProvider.GetRequiredService<IClock>();

            var tickets = await ticketRepository.GetSlaActiveTicketsAsync(200);
            foreach (var ticket in tickets)
            {
                await ProcessTicketAsync(ticket, policyRepository, availabilityService, distributedEventBus, clock, logger);
            }

            await unitOfWork.SaveChangesAsync();
            await unitOfWork.CompleteAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SLA scanner iteration failed");
        }
    }

    protected virtual async Task ProcessTicketAsync(
        Ticket ticket,
        ISlaPolicyRepository policyRepository,
        IAvailabilityCalendarService availabilityService,
        IDistributedEventBus distributedEventBus,
        IClock clock,
        ILogger logger)
    {
        try
        {
            var policy = await policyRepository.FindBestAsync(ticket.Priority, ticket.ProjectId, ticket.CategoryId, ticket.TenantId);
            if (policy == null)
            {
                return;
            }

            var target = policy.FindTarget(ticket.Priority);
            if (target == null)
            {
                return;
            }

            var effectiveNow = ticket.SlaPausedSinceAt ?? clock.Now;
            var created = ticket.CreationTime == default ? clock.Now : ticket.CreationTime;

            var responseBreached = false;
            var responseAtRisk = false;
            if (ticket.FirstRespondedAt == null && ticket.ResponseDueAt != null)
            {
                var budget = await availabilityService.ElapsedWorkingTimeAsync(policy.CalendarId, created, ticket.ResponseDueAt.Value);
                var consumed = await availabilityService.ElapsedWorkingTimeAsync(policy.CalendarId, created, effectiveNow);
                responseBreached = effectiveNow > ticket.ResponseDueAt.Value;
                responseAtRisk = !responseBreached && budget > TimeSpan.Zero && consumed >= TimeSpan.FromTicks(budget.Ticks * policy.AtRiskPercent / 100);
            }

            var resolutionBreached = false;
            var resolutionAtRisk = false;
            if (ticket.ResolutionDueAt != null)
            {
                var budget = await availabilityService.ElapsedWorkingTimeAsync(policy.CalendarId, created, ticket.ResolutionDueAt.Value);
                var consumed = await availabilityService.ElapsedWorkingTimeAsync(policy.CalendarId, created, effectiveNow);
                resolutionBreached = effectiveNow > ticket.ResolutionDueAt.Value;
                resolutionAtRisk = !resolutionBreached && budget > TimeSpan.Zero && consumed >= TimeSpan.FromTicks(budget.Ticks * policy.AtRiskPercent / 100);
            }

            var newStatus = ticket.SlaPausedSinceAt != null
                ? TicketSlaStatus.Paused
                : (responseBreached || resolutionBreached
                    ? TicketSlaStatus.Breached
                    : (responseAtRisk || resolutionAtRisk
                        ? TicketSlaStatus.AtRisk
                        : TicketSlaStatus.OnTrack));

            if (newStatus == ticket.SlaStatus)
            {
                return;
            }

            ticket.UpdateSlaStatus(newStatus);

            if (newStatus == TicketSlaStatus.AtRisk)
            {
                await distributedEventBus.PublishAsync(BuildEto<SlaAtRiskEto>(ticket, eto =>
                {
                    eto.ResponseDueAt = ticket.ResponseDueAt;
                    eto.ResolutionDueAt = ticket.ResolutionDueAt;
                }));
            }
            else if (newStatus == TicketSlaStatus.Breached)
            {
                await distributedEventBus.PublishAsync(BuildEto<SlaBreachedEto>(ticket, eto =>
                {
                    eto.ResponseBreached = responseBreached;
                    eto.ResolutionBreached = resolutionBreached;
                    eto.ResponseDueAt = ticket.ResponseDueAt;
                    eto.ResolutionDueAt = ticket.ResolutionDueAt;
                }));
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SLA scanner failed for ticket {TicketId}", ticket.Id);
        }
    }

    protected virtual T BuildEto<T>(Ticket ticket, Action<T>? configure = null) where T : TicketEto, new()
    {
        var eto = new T
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            TicketNumber = ticket.Number,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            WorkflowStatusId = ticket.WorkflowStatusId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            AssigneeId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            OccurredAt = DateTime.UtcNow
        };

        configure?.Invoke(eto);
        return eto;
    }
}
