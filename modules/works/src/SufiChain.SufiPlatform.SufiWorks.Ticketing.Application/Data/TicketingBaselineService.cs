using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using CalendarEntity = SufiChain.SufiPlatform.Calendar.Calendars.Calendar;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;

/// <summary>
/// Idempotent baseline for ticketing: OUs, queues, SLA calendar/policies, priority rules,
/// and routing. Used by data seed and by <see cref="HelpDeskProjectCreatedEto"/> handling.
/// </summary>
public class TicketingBaselineService : ITransientDependency
{
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICurrentTenant _currentTenant;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IOrganizationUnitRepository _organizationUnitRepository;
    private readonly OrganizationUnitManager _organizationUnitManager;
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly ICalendarRepository _calendarRepository;
    private readonly CalendarManager _calendarManager;
    private readonly ISlaPolicyRepository _slaPolicyRepository;
    private readonly IRoutingRuleRepository _routingRuleRepository;
    private readonly IWorkQueueRepository _workQueueRepository;
    private readonly IPriorityRuleRepository _priorityRuleRepository;
    private readonly ITicketWorkflowRepository _workflows;

    public TicketingBaselineService(
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IHelpDeskProjectRepository projectRepository,
        IOrganizationUnitRepository organizationUnitRepository,
        OrganizationUnitManager organizationUnitManager,
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        ICalendarRepository calendarRepository,
        CalendarManager calendarManager,
        ISlaPolicyRepository slaPolicyRepository,
        IRoutingRuleRepository routingRuleRepository,
        IWorkQueueRepository workQueueRepository,
        IPriorityRuleRepository priorityRuleRepository,
        ITicketWorkflowRepository workflows)
    {
        _guidGenerator = guidGenerator;
        _currentTenant = currentTenant;
        _projectRepository = projectRepository;
        _organizationUnitRepository = organizationUnitRepository;
        _organizationUnitManager = organizationUnitManager;
        _userManager = userManager;
        _userRepository = userRepository;
        _calendarRepository = calendarRepository;
        _calendarManager = calendarManager;
        _slaPolicyRepository = slaPolicyRepository;
        _routingRuleRepository = routingRuleRepository;
        _workQueueRepository = workQueueRepository;
        _priorityRuleRepository = priorityRuleRepository;
        _workflows = workflows;
    }

    public virtual async Task EnsureAllAsync(Guid? tenantId, CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(tenantId))
        {
            var ous = await EnsureOrganizationUnitsAsync(tenantId);
            await EnsureAdminMembershipAsync(ous);
            await EnsureWorkQueuesAsync(tenantId, ous);

            var calendar = await EnsureSlaCalendarAsync(tenantId);
            await EnsureGlobalSlaPoliciesAsync(tenantId, calendar.Id);
            await EnsurePriorityRulesAsync(tenantId);
            await EnsureGlobalRoutingRulesAsync(tenantId, ous);

            var projects = (await _projectRepository.GetActiveListAsync(cancellationToken))
                .Where(p => p.TenantId == tenantId)
                .ToList();

            foreach (var project in projects)
            {
                await EnsureProjectAsync(project.Id, project.Name, tenantId, ous, calendar.Id);
            }
        }
    }

    public virtual async Task EnsureProjectAsync(
        Guid projectId,
        string projectName,
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(tenantId))
        {
            var ous = await EnsureOrganizationUnitsAsync(tenantId);
            await EnsureWorkQueuesAsync(tenantId, ous);
            var calendar = await EnsureSlaCalendarAsync(tenantId);
            await EnsureProjectAsync(projectId, projectName, tenantId, ous, calendar.Id);
        }
    }

    protected virtual async Task EnsureProjectAsync(
        Guid projectId,
        string projectName,
        Guid? tenantId,
        IReadOnlyDictionary<string, OrganizationUnit> ous,
        Guid calendarId)
    {
        await EnsureSlaPolicyAsync(
            tenantId,
            TicketingBaselineSeedTexts.ProjectSlaPolicyName(projectName),
            calendarId,
            projectId,
            isActive: true,
            targets: StandardTargets());

        await EnsureRoutingRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.ProjectRoutingRuleName(projectName),
            ous[TicketingBaselineSeedTexts.OuSupportL1].Id,
            projectId,
            order: 10,
            isActive: true);

        await TicketWorkflowProjectProvisioner.EnsureDefaultAsync(_workflows, tenantId, projectId, _guidGenerator.Create);
    }

    protected virtual async Task<IReadOnlyDictionary<string, OrganizationUnit>> EnsureOrganizationUnitsAsync(Guid? tenantId)
    {
        var names = new[]
        {
            TicketingBaselineSeedTexts.OuSupportL1,
            TicketingBaselineSeedTexts.OuSupportL2,
            TicketingBaselineSeedTexts.OuEscalations
        };

        var result = new Dictionary<string, OrganizationUnit>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var existing = await _organizationUnitRepository.GetAsync(name, includeDetails: false);
            if (existing != null)
            {
                result[name] = existing;
                continue;
            }

            var ou = new OrganizationUnit(_guidGenerator.Create(), name, parentId: null, tenantId);
            await _organizationUnitManager.CreateAsync(ou);
            result[name] = ou;
        }

        return result;
    }

    protected virtual async Task EnsureAdminMembershipAsync(IReadOnlyDictionary<string, OrganizationUnit> ous)
    {
        var admin = await _userRepository.FindByNormalizedUserNameAsync(_userManager.NormalizeName("admin"));
        if (admin == null)
        {
            return;
        }

        foreach (var ou in ous.Values)
        {
            await _userManager.AddToOrganizationUnitAsync(admin, ou);
        }
    }

    protected virtual async Task EnsureWorkQueuesAsync(
        Guid? tenantId,
        IReadOnlyDictionary<string, OrganizationUnit> ous)
    {
        await EnsureWorkQueueAsync(
            tenantId,
            TicketingBaselineSeedTexts.QueueSupportL1,
            ous[TicketingBaselineSeedTexts.OuSupportL1].Id);
        await EnsureWorkQueueAsync(
            tenantId,
            TicketingBaselineSeedTexts.QueueSupportL2,
            ous[TicketingBaselineSeedTexts.OuSupportL2].Id);
        await EnsureWorkQueueAsync(
            tenantId,
            TicketingBaselineSeedTexts.QueueEscalations,
            ous[TicketingBaselineSeedTexts.OuEscalations].Id);
    }

    protected virtual async Task EnsureWorkQueueAsync(Guid? tenantId, string name, Guid organizationUnitId)
    {
        var existing = await _workQueueRepository.GetListByOrganizationUnitAsync(organizationUnitId);
        if (existing.Any(q => string.Equals(q.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await _workQueueRepository.InsertAsync(
            new WorkQueue(_guidGenerator.Create(), tenantId, name, organizationUnitId),
            autoSave: true);
    }

    protected virtual async Task<CalendarEntity> EnsureSlaCalendarAsync(Guid? tenantId)
    {
        // Dedicated business-hours calendar for SLA. Do not reuse the host "default"
        // calendar (e.g. Hijri holiday seed): that calendar often has Closed exceptions
        // and no working-hour rules, which makes AddWorkingDuration return DateTime.MaxValue.
        var existing = await _calendarRepository.FindByNameAsync(tenantId, TicketingBaselineSeedTexts.SlaCalendarName);
        if (existing != null)
        {
            await EnsureBusinessHoursAsync(existing);
            return existing;
        }

        var calendar = await _calendarManager.CreateAsync(
            _guidGenerator.Create(),
            tenantId,
            TicketingBaselineSeedTexts.SlaCalendarName,
            CalendarKind.Public,
            ResolveDefaultTimeZoneId(),
            isDefault: false,
            isAlwaysOpen: false);

        ApplyStandardBusinessHours(calendar);
        await _calendarRepository.InsertAsync(calendar, autoSave: true);
        return calendar;
    }

    protected virtual async Task EnsureBusinessHoursAsync(CalendarEntity calendar)
    {
        if (calendar.IsAlwaysOpen || calendar.WorkingHourRules.Count > 0)
        {
            return;
        }

        ApplyStandardBusinessHours(calendar);
        await _calendarRepository.UpdateAsync(calendar, autoSave: true);
    }

    protected virtual void ApplyStandardBusinessHours(CalendarEntity calendar)
    {
        var days = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };

        var rules = new List<WorkingHourRule>(days.Length);
        for (var i = 0; i < days.Length; i++)
        {
            rules.Add(new WorkingHourRule(
                _guidGenerator.Create(),
                calendar.Id,
                days[i],
                new TimeOnly(9, 0),
                new TimeOnly(17, 0),
                i));
        }

        calendar.ReplaceWorkingHours(rules);
    }

    protected virtual string ResolveDefaultTimeZoneId()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time", "UTC" })
        {
            try
            {
                _ = TimeZoneInfo.FindSystemTimeZoneById(id);
                return id;
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                // try next
            }
        }

        return TimeZoneInfo.Utc.Id;
    }

    protected virtual async Task EnsureGlobalSlaPoliciesAsync(Guid? tenantId, Guid calendarId)
    {
        await EnsureSlaPolicyAsync(
            tenantId,
            TicketingBaselineSeedTexts.StandardSlaPolicyName,
            calendarId,
            projectId: null,
            isActive: true,
            targets: StandardTargets());

        await EnsureSlaPolicyAsync(
            tenantId,
            TicketingBaselineSeedTexts.ExpressSlaPolicyName,
            calendarId,
            projectId: null,
            isActive: false,
            targets: ExpressTargets());
    }

    protected virtual async Task EnsureSlaPolicyAsync(
        Guid? tenantId,
        string name,
        Guid calendarId,
        Guid? projectId,
        bool isActive,
        IReadOnlyList<(TicketPriority Priority, int ResponseMinutes, int ResolutionMinutes)> targets)
    {
        var all = await _slaPolicyRepository.GetListAsync();
        var existing = all.FirstOrDefault(p =>
            string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)
            && p.ProjectId == projectId);

        if (existing != null)
        {
            // Retarget policies that were seeded against a non-business calendar (no hours).
            if (existing.CalendarId != calendarId)
            {
                existing.SetCalendar(calendarId, existing.AtRiskPercent);
                await _slaPolicyRepository.UpdateAsync(existing, autoSave: true);
            }

            return;
        }

        var policy = new SlaPolicy(
            _guidGenerator.Create(),
            tenantId,
            name,
            calendarId,
            atRiskPercent: 80,
            projectId,
            categoryId: null);

        foreach (var (priority, responseMinutes, resolutionMinutes) in targets)
        {
            policy.SetTarget(_guidGenerator.Create(), priority, responseMinutes, resolutionMinutes);
        }

        policy.SetActive(isActive);
        await _slaPolicyRepository.InsertAsync(policy, autoSave: true);
    }

    protected virtual IReadOnlyList<(TicketPriority Priority, int ResponseMinutes, int ResolutionMinutes)> StandardTargets()
        =>
        [
            (TicketPriority.Low, 8 * 60, 5 * 8 * 60),
            (TicketPriority.Normal, 4 * 60, 3 * 8 * 60),
            (TicketPriority.High, 2 * 60, 8 * 60),
            (TicketPriority.Urgent, 60, 4 * 60),
            (TicketPriority.Critical, 30, 2 * 60)
        ];

    protected virtual IReadOnlyList<(TicketPriority Priority, int ResponseMinutes, int ResolutionMinutes)> ExpressTargets()
        =>
        [
            (TicketPriority.Low, 4 * 60, 3 * 8 * 60),
            (TicketPriority.Normal, 2 * 60, 8 * 60),
            (TicketPriority.High, 60, 4 * 60),
            (TicketPriority.Urgent, 30, 2 * 60),
            (TicketPriority.Critical, 15, 60)
        ];

    protected virtual async Task EnsurePriorityRulesAsync(Guid? tenantId)
    {
        await EnsurePriorityRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.PriorityVip,
            PriorityRuleCondition.VipRequester,
            TicketPriority.Critical,
            matchValue: null,
            order: 10);

        await EnsurePriorityRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.PriorityOutageKeyword,
            PriorityRuleCondition.Keyword,
            TicketPriority.Critical,
            matchValue: TicketingBaselineSeedTexts.OutageKeywordMatchValue,
            order: 20);

        await EnsurePriorityRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.PriorityUrgentKeyword,
            PriorityRuleCondition.Keyword,
            TicketPriority.Urgent,
            matchValue: TicketingBaselineSeedTexts.UrgentKeywordMatchValue,
            order: 30);

        await EnsurePriorityRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.PriorityPhoneChannel,
            PriorityRuleCondition.Channel,
            TicketPriority.High,
            matchValue: nameof(TicketChannelOrigin.Phone),
            order: 40);
    }

    protected virtual async Task EnsurePriorityRuleAsync(
        Guid? tenantId,
        string name,
        PriorityRuleCondition condition,
        TicketPriority resultPriority,
        string? matchValue,
        int order)
    {
        var existing = await _priorityRuleRepository.GetListAsync();
        if (existing.Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        await _priorityRuleRepository.InsertAsync(
            new PriorityRule(
                _guidGenerator.Create(),
                tenantId,
                name,
                condition,
                resultPriority,
                matchValue,
                order,
                projectId: null),
            autoSave: true);
    }

    protected virtual async Task EnsureGlobalRoutingRulesAsync(
        Guid? tenantId,
        IReadOnlyDictionary<string, OrganizationUnit> ous)
    {
        var l1 = ous[TicketingBaselineSeedTexts.OuSupportL1].Id;
        var l2 = ous[TicketingBaselineSeedTexts.OuSupportL2].Id;
        var escalations = ous[TicketingBaselineSeedTexts.OuEscalations].Id;

        await EnsureRoutingRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.RoutingDefaultL1,
            l1,
            projectId: null,
            order: 100,
            isActive: true);

        await EnsureRoutingRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.RoutingTemplateL2,
            l2,
            projectId: null,
            order: 200,
            isActive: false);

        await EnsureRoutingRuleAsync(
            tenantId,
            TicketingBaselineSeedTexts.RoutingTemplateEscalations,
            escalations,
            projectId: null,
            order: 300,
            isActive: false);
    }

    protected virtual async Task EnsureRoutingRuleAsync(
        Guid? tenantId,
        string name,
        Guid organizationUnitId,
        Guid? projectId,
        int order,
        bool isActive)
    {
        var existing = await _routingRuleRepository.GetListAsync();
        if (existing.Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)
                              && r.ProjectId == projectId))
        {
            return;
        }

        var rule = new RoutingRule(
            _guidGenerator.Create(),
            tenantId,
            name,
            organizationUnitId,
            projectId,
            categoryId: null,
            requiredRoleId: null,
            order);

        rule.SetActive(isActive);
        await _routingRuleRepository.InsertAsync(rule, autoSave: true);
    }
}
