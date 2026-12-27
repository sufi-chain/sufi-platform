using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.Calendar.Availability;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// SLA computation using the Calendar module's <see cref="IAvailabilityCalendarService"/>.
/// Due dates are working-time adjusted at creation. Returns empty due dates when no
/// <see cref="Sla.SlaPolicy"/> is configured for the ticket's priority/scope (ticket runs
/// without SLA). Replaces <c>NullSlaComputationService</c>.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ISlaComputationService))]
public class CalendarSlaComputationService : ISlaComputationService, ITransientDependency
{
    private readonly ISlaPolicyRepository _policyRepository;
    private readonly IAvailabilityCalendarService _availabilityService;
    private readonly IClock _clock;

    public CalendarSlaComputationService(
        ISlaPolicyRepository policyRepository,
        IAvailabilityCalendarService availabilityService,
        IClock clock)
    {
        _policyRepository = policyRepository;
        _availabilityService = availabilityService;
        _clock = clock;
    }

    public virtual async Task<SlaDueDates> ComputeDueDatesAsync(SlaComputationContext context, CancellationToken cancellationToken = default)
    {
        var policy = await _policyRepository.FindBestAsync(context.Priority, context.ProjectId, context.CategoryId, context.TenantId, cancellationToken);
        if (policy == null)
        {
            return new SlaDueDates();
        }

        var target = policy.FindTarget(context.Priority);
        if (target == null)
        {
            return new SlaDueDates { AppliedPolicyId = policy.Id };
        }

        var start = context.CreatedAt == default ? _clock.Now : context.CreatedAt;

        DateTime? responseDueAt = null;
        if (target.ResponseMinutes > 0)
        {
            responseDueAt = NormalizeDueAt(await _availabilityService.AddWorkingDurationAsync(
                policy.CalendarId, start, TimeSpan.FromMinutes(target.ResponseMinutes), cancellationToken));
        }

        DateTime? resolutionDueAt = null;
        if (target.ResolutionMinutes > 0)
        {
            resolutionDueAt = NormalizeDueAt(await _availabilityService.AddWorkingDurationAsync(
                policy.CalendarId, start, TimeSpan.FromMinutes(target.ResolutionMinutes), cancellationToken));
        }

        return new SlaDueDates
        {
            ResponseDueAt = responseDueAt,
            ResolutionDueAt = resolutionDueAt,
            AppliedPolicyId = policy.Id
        };
    }

    /// <summary>
    /// <see cref="IAvailabilityCalendarService.AddWorkingDurationAsync"/> returns
    /// <see cref="DateTime.MaxValue"/> when the calendar has no openable hours. Persist
    /// that as "no due date" instead of a fake far-future deadline.
    /// </summary>
    protected virtual DateTime? NormalizeDueAt(DateTime dueAt) =>
        dueAt >= DateTime.MaxValue.AddDays(-1) ? null : dueAt;
}
