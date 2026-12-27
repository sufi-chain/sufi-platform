using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;

/// <summary>
/// MVP automation orchestrator. Runs the strategy engines in sequence and applies
/// their decisions to the ticket via <see cref="TicketManager"/>. App services call
/// only this interface; engines are never called directly. An Elsa-backed orchestrator
/// can replace this class with <c>[Dependency(ReplaceServices = true)]</c>.
/// </summary>
public class DefaultTicketAutomationOrchestrator : ITicketAutomationOrchestrator, ITransientDependency
{
    private readonly ITicketRepository _ticketRepository;
    private readonly TicketManager _ticketManager;
    private readonly IPriorityEngine _priorityEngine;
    private readonly ITicketRoutingService _routingService;
    private readonly IAssignmentService _assignmentService;
    private readonly ISlaComputationService _slaComputationService;
    private readonly IEscalationEngine _escalationEngine;
    private readonly INotificationDispatcher _notificationDispatcher;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IRepository<TicketWatcher, Guid>? _watchers;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserTicketAutomationEngine? _userRules;
    private readonly ITicketWorkflowRepository? _workflows;

    public DefaultTicketAutomationOrchestrator(
        ITicketRepository ticketRepository,
        TicketManager ticketManager,
        IPriorityEngine priorityEngine,
        ITicketRoutingService routingService,
        IAssignmentService assignmentService,
        ISlaComputationService slaComputationService,
        IEscalationEngine escalationEngine,
        INotificationDispatcher notificationDispatcher,
        IUnitOfWorkManager unitOfWorkManager,
        IDistributedEventBus distributedEventBus,
        IRepository<TicketWatcher, Guid>? watchers = null,
        ICurrentUser? currentUser = null,
        IUserTicketAutomationEngine? userRules = null,
        ITicketWorkflowRepository? workflows = null)
    {
        _ticketRepository = ticketRepository;
        _ticketManager = ticketManager;
        _priorityEngine = priorityEngine;
        _routingService = routingService;
        _assignmentService = assignmentService;
        _slaComputationService = slaComputationService;
        _escalationEngine = escalationEngine;
        _notificationDispatcher = notificationDispatcher;
        _unitOfWorkManager = unitOfWorkManager;
        _distributedEventBus = distributedEventBus;
        _watchers = watchers;
        _currentUser = currentUser;
        _userRules = userRules;
        _workflows = workflows;
    }

    public virtual async Task OnTicketCreatedAsync(TicketAutomationContext context, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.FindAsync(context.TicketId, includeDetails: true, cancellationToken);
        if (ticket == null)
        {
            return;
        }

        // 1. Priority
        var priority = await _priorityEngine.EvaluateAsync(new TicketPriorityContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            Subject = ticket.Subject,
            Description = ticket.Description,
            RequesterUserId = ticket.RequesterUserId,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            ChannelOrigin = ticket.ChannelOrigin,
            FallbackPriority = ticket.Priority
        }, cancellationToken);

        if (priority != ticket.Priority)
        {
            _ticketManager.SetPriority(ticket, priority);
        }

        // 2. Routing → OU / work queue
        var routing = await _routingService.ResolveOuAsync(new TicketRoutingContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            Subject = ticket.Subject
        }, cancellationToken);

        if (routing.Routed)
        {
            _ticketManager.Route(ticket, routing.OrganizationUnitId, routing.WorkQueueId);
        }

        // 3. Assignment
        var assignment = await _assignmentService.TryAssignAsync(new TicketAssignmentContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = routing.WorkQueueId,
            Priority = ticket.Priority
        }, cancellationToken);

        if (assignment.Assigned && assignment.AgentId != null)
        {
            _ticketManager.Assign(ticket, assignment.AgentId.Value, ticket.OrganizationUnitId);
        }
        else if (routing.Routed)
        {
            // No eligible agent → leave in queue for manual claim and signal escalation/reporting.
            await _distributedEventBus.PublishAsync(new AgentUnavailableEto
            {
                Id = Guid.NewGuid(),
                TicketId = ticket.Id,
                TenantId = ticket.TenantId,
                OrganizationUnitId = ticket.OrganizationUnitId,
                WorkQueueId = routing.WorkQueueId,
                Reason = assignment.Reason,
                OccurredAt = DateTime.UtcNow
            });
        }

        // 4. SLA due dates
        await ApplySlaDueDatesAsync(ticket, context.CreatedAt, cancellationToken);

        await _ticketRepository.UpdateAsync(ticket, cancellationToken: cancellationToken);
        await _unitOfWorkManager.Current.SaveChangesAsync(cancellationToken);

        // 5. Notification
        await _notificationDispatcher.DispatchAsync(await WithWatchersAsync(ToNotification(context, nameof(TicketEventType.Created)), cancellationToken), cancellationToken);
        await RunUserRulesAsync(new TicketAutomationSignal
        {
            TicketId = context.TicketId,
            Trigger = TicketAutomationTriggerKind.Created
        }, cancellationToken);
    }

    public virtual async Task RefreshSlaDueDatesAsync(TicketAutomationContext context, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.FindAsync(context.TicketId, cancellationToken: cancellationToken);
        if (ticket == null || !await TryBindStatusAsync(ticket, cancellationToken) || ticket.IsTerminal)
        {
            return;
        }

        await ApplySlaDueDatesAsync(
            ticket,
            context.CreatedAt == default ? ticket.CreationTime : context.CreatedAt,
            cancellationToken);
        await _ticketRepository.UpdateAsync(ticket, cancellationToken: cancellationToken);
    }

    protected virtual async Task ApplySlaDueDatesAsync(Ticket ticket, DateTime createdAt, CancellationToken cancellationToken)
    {
        var sla = await _slaComputationService.ComputeDueDatesAsync(new SlaComputationContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            ProjectId = ticket.ProjectId,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            CreatedAt = createdAt
        }, cancellationToken);

        ticket.SetSlaDueDates(sla.ResponseDueAt, sla.ResolutionDueAt);
    }

    public virtual async Task OnTransitionAsync(TicketAutomationContext context, TicketWorkflowTransitionInfo transition, CancellationToken cancellationToken = default)
    {
        var enteredWaiting = transition.ToPausesSla && !transition.FromPausesSla;
        var leftWaiting = transition.FromPausesSla && !transition.ToPausesSla;

        if (enteredWaiting || leftWaiting)
        {
            var ticket = await _ticketRepository.FindAsync(context.TicketId, cancellationToken: cancellationToken);
            if (ticket != null)
            {
                if (enteredWaiting)
                {
                    ticket.PauseSla(DateTime.UtcNow);
                }
                else if (leftWaiting)
                {
                    ticket.ResumeSla(DateTime.UtcNow);
                }

                await _ticketRepository.UpdateAsync(ticket, cancellationToken: cancellationToken);
            }
        }

        await _notificationDispatcher.DispatchAsync(await WithWatchersAsync(ToNotification(context, nameof(TicketEventType.StatusChanged)), cancellationToken), cancellationToken);
        await RunUserRulesAsync(new TicketAutomationSignal
        {
            TicketId = context.TicketId,
            Trigger = TicketAutomationTriggerKind.Transitioned,
            ChangedField = TicketAutomationField.WorkflowStatus,
            FromStatusId = transition.FromStatusId,
            ToStatusId = transition.ToStatusId,
            PreviousValue = transition.FromStatusId.ToString(),
            CurrentValue = transition.ToStatusId.ToString()
        }, cancellationToken);
    }

    public virtual async Task OnSlaThresholdAsync(TicketAutomationContext context, SlaThresholdKind kind, CancellationToken cancellationToken = default)
    {
        var escalation = await _escalationEngine.HandleAsync(new EscalationContext
        {
            TicketId = context.TicketId,
            TenantId = context.TenantId,
            OrganizationUnitId = context.OrganizationUnitId,
            CurrentAgentId = context.AssignedAgentId,
            Tier = 1,
            ThresholdKind = kind,
            Reason = kind.ToString()
        }, cancellationToken);

        if (escalation.Reassigned || escalation.ReferredUp || escalation.NewAgentId != null)
        {
            var ticket = await _ticketRepository.FindAsync(context.TicketId, cancellationToken: cancellationToken);
            if (ticket != null && await TryBindStatusAsync(ticket, cancellationToken))
            {
                if (escalation.NewOrganizationUnitId != null)
                {
                    _ticketManager.ReferToOrganizationUnit(ticket, escalation.NewOrganizationUnitId.Value, escalation.Reason);
                }

                if (escalation.NewAgentId != null && !(ticket.ResolvedAt != null && ticket.ClosedAt == null))
                {
                    _ticketManager.Reassign(ticket, escalation.NewAgentId.Value, ticket.OrganizationUnitId);
                }

                ticket.RecordEscalation(escalation.ReferredUp ? 2 : 1, escalation.NewAgentId, escalation.Reason, DateTime.UtcNow);
                await _ticketRepository.UpdateAsync(ticket, cancellationToken: cancellationToken);
            }
        }

        await _notificationDispatcher.DispatchAsync(await WithWatchersAsync(ToNotification(context, kind == SlaThresholdKind.Breached ? nameof(TicketEventType.SlaBreached) : nameof(TicketEventType.SlaAtRisk)), cancellationToken), cancellationToken);
    }

    public virtual async Task OnCommentAddedAsync(TicketAutomationContext context, Guid commentId, bool isInternalNote, CancellationToken cancellationToken = default)
    {
        var eventName = isInternalNote ? nameof(TicketEventType.NoteAdded) : nameof(TicketEventType.Replied);
        var notification = ToNotification(context, eventName);
        if (isInternalNote)
        {
            // An internal note is for agents. The requester (the live-chat visitor) must not be told it exists.
            notification.RequesterUserId = null;
        }

        await _notificationDispatcher.DispatchAsync(await WithWatchersAsync(notification, cancellationToken), cancellationToken);
    }

    public virtual async Task OnAssignmentChangedAsync(TicketAutomationContext context, Guid? previousAgentId, CancellationToken cancellationToken = default)
    {
        await _notificationDispatcher.DispatchAsync(await WithWatchersAsync(ToNotification(context, nameof(TicketEventType.Assigned)), cancellationToken), cancellationToken);
        await RunUserRulesAsync(new TicketAutomationSignal
        {
            TicketId = context.TicketId,
            Trigger = TicketAutomationTriggerKind.FieldChanged,
            ChangedField = TicketAutomationField.Assignee,
            PreviousValue = previousAgentId?.ToString(),
            CurrentValue = context.AssignedAgentId?.ToString()
        }, cancellationToken);
    }

    protected virtual async Task RunUserRulesAsync(TicketAutomationSignal signal, CancellationToken cancellationToken)
    {
        if (_userRules == null)
        {
            return;
        }

        await _userRules.EvaluateAsync(signal, cancellationToken);
    }

    private async Task<TicketNotificationContext> WithWatchersAsync(TicketNotificationContext notification, CancellationToken cancellationToken)
    {
        notification.ActorUserId ??= _currentUser?.Id;
        if (_watchers == null)
        {
            return notification;
        }

        var rows = await _watchers.GetListAsync(watcher => watcher.TicketId == notification.TicketId, cancellationToken: cancellationToken);
        notification.ExtraRecipientUserIds = rows.Select(row => row.UserId).ToList();
        return notification;
    }

    private static TicketNotificationContext ToNotification(TicketAutomationContext context, string eventName)
    {
        return new TicketNotificationContext
        {
            TicketId = context.TicketId,
            TenantId = context.TenantId,
            ProjectId = context.ProjectId,
            TicketNumber = context.TicketNumber,
            EventName = eventName,
            Priority = context.Priority,
            AssigneeId = context.AssignedAgentId,
            OrganizationUnitId = context.OrganizationUnitId,
            RequesterUserId = context.RequesterUserId
        };
    }

    private async Task<bool> TryBindStatusAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (ticket.TryGetBoundStatus() != null)
        {
            return true;
        }

        if (_workflows == null)
        {
            return false;
        }

        var workflow = await _workflows.FindByStatusIdAsync(ticket.WorkflowStatusId, cancellationToken);
        if (workflow == null)
        {
            return false;
        }

        ticket.Bind(workflow);
        return true;
    }
}
