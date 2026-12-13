using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public class UserTicketAutomationEngine : IUserTicketAutomationEngine, ITransientDependency
{
    public const int ScheduledTicketCap = 50;

    private readonly ITicketAutomationRuleRepository _rules;
    private readonly ITicketAutomationRuleRunRepository _runs;
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly INotificationDispatcher _notifications;
    private readonly IFeatureChecker _features;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public IAbpLazyServiceProvider? LazyServiceProvider { get; set; }

    public UserTicketAutomationEngine(
        ITicketAutomationRuleRepository rules,
        ITicketAutomationRuleRunRepository runs,
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        INotificationDispatcher notifications,
        IFeatureChecker features,
        IGuidGenerator guidGenerator,
        IClock clock,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _rules = rules;
        _runs = runs;
        _tickets = tickets;
        _workflows = workflows;
        _notifications = notifications;
        _features = features;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task EvaluateAsync(TicketAutomationSignal signal, CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return;
        }

        var ticket = await _tickets.FindAsync(signal.TicketId, includeDetails: true, cancellationToken: cancellationToken);
        if (ticket == null)
        {
            return;
        }

        await BindAsync(ticket, cancellationToken);
        var facts = TicketAutomationFacts.FromTicket(
            ticket,
            signal.Trigger,
            signal.ChangedField,
            signal.PreviousValue,
            signal.CurrentValue,
            signal.FromStatusId,
            signal.ToStatusId);
        var rules = await _rules.GetEnabledAsync(ticket.ProjectId, signal.Trigger, cancellationToken);
        foreach (var rule in rules.OrderBy(item => item.SortOrder).ThenBy(item => item.Name))
        {
            await RunRuleAsync(rule, ticket, facts, cancellationToken);
        }
    }

    public virtual async Task RunScheduledAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return;
        }

        var rules = await _rules.GetEnabledScheduledAsync(cancellationToken);
        foreach (var rule in rules.Where(item => item.IsDue(utcNow)).OrderBy(item => item.SortOrder))
        {
            var tickets = await _tickets.GetOpenTicketsForAutomationAsync(rule.ProjectId, ScheduledTicketCap, cancellationToken);
            foreach (var ticket in tickets)
            {
                await BindAsync(ticket, cancellationToken);
                var facts = TicketAutomationFacts.FromTicket(ticket, TicketAutomationTriggerKind.Scheduled);
                await RunRuleAsync(rule, ticket, facts, cancellationToken);
            }

            var tracked = await _rules.FindWithDetailsAsync(rule.Id, cancellationToken) ?? rule;
            tracked.MarkScheduled(utcNow);
            await _rules.UpdateAsync(tracked, cancellationToken: cancellationToken);
        }

        await SaveAsync(cancellationToken);
    }

    protected virtual async Task RunRuleAsync(
        TicketAutomationRule rule,
        Ticket ticket,
        TicketAutomationFacts facts,
        CancellationToken cancellationToken)
    {
        var started = _clock.Now;
        if (!TicketAutomationMatcher.TriggerMatches(rule, facts))
        {
            return;
        }

        if (!TicketAutomationMatcher.ConditionsMatch(rule, facts))
        {
            await WriteRunAsync(rule, ticket, facts, TicketAutomationRunOutcome.Skipped, 0, Guid.Empty, "conditions", started, 0, cancellationToken);
            return;
        }

        var lease = TicketAutomationLoopGuard.TryEnter(rule.Id, ticket.Id);
        if (!lease.Allowed)
        {
            await WriteRunAsync(
                rule,
                ticket,
                facts,
                TicketAutomationRunOutcome.LoopGuarded,
                lease.Depth,
                lease.ChainId,
                lease.Reason,
                started,
                0,
                cancellationToken);
            return;
        }

        try
        {
            var applied = await ExecuteActionsAsync(rule, ticket, cancellationToken);
            await WriteRunAsync(
                rule,
                ticket,
                facts,
                TicketAutomationRunOutcome.Succeeded,
                lease.Depth,
                lease.ChainId,
                null,
                started,
                applied,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await WriteRunAsync(
                rule,
                ticket,
                facts,
                TicketAutomationRunOutcome.Failed,
                lease.Depth,
                lease.ChainId,
                ex is BusinessException business ? business.Code : ex.Message,
                started,
                0,
                cancellationToken);
        }
        finally
        {
            TicketAutomationLoopGuard.Exit(lease.Previous);
        }
    }

    protected virtual async Task<int> ExecuteActionsAsync(
        TicketAutomationRule rule,
        Ticket ticket,
        CancellationToken cancellationToken)
    {
        var applied = 0;
        foreach (var action in rule.Actions.OrderBy(item => item.SortOrder))
        {
            switch (action.Kind)
            {
                case TicketAutomationActionKind.Transition:
                    await TransitionAsync(ticket, action.ToWorkflowStatusId!.Value, cancellationToken);
                    break;
                case TicketAutomationActionKind.Assign:
                    await AssignAsync(ticket, action.AssigneeUserId!.Value, cancellationToken);
                    break;
                case TicketAutomationActionKind.Comment:
                    await CommentAsync(ticket, action, cancellationToken);
                    break;
                case TicketAutomationActionKind.SetField:
                    await SetFieldAsync(ticket, action, cancellationToken);
                    break;
                case TicketAutomationActionKind.Notify:
                    await NotifyAsync(ticket, action, cancellationToken);
                    break;
            }

            applied++;
        }

        return applied;
    }

    protected virtual async Task TransitionAsync(Ticket ticket, Guid toStatusId, CancellationToken cancellationToken)
    {
        await BindAsync(ticket, cancellationToken);
        var from = ticket.RequireStatus();
        if (from.Id == toStatusId)
        {
            return;
        }

        ticket.TransitionTo(toStatusId, _clock.Now, actorUserId: null);
        await _tickets.UpdateAsync(ticket, cancellationToken: cancellationToken);
        await SaveAsync(cancellationToken);
        var to = ticket.RequireStatus();
        await Orchestrator().OnTransitionAsync(ToContext(ticket), new TicketWorkflowTransitionInfo
        {
            FromStatusId = from.Id,
            ToStatusId = to.Id,
            FromPausesSla = from.PausesSla,
            ToPausesSla = to.PausesSla,
            ToStopsSla = to.StopsSla,
            ToIsFinal = to.IsFinal,
            ToKey = to.Key ?? string.Empty
        }, cancellationToken);
    }

    protected virtual async Task AssignAsync(Ticket ticket, Guid agentId, CancellationToken cancellationToken)
    {
        await BindAsync(ticket, cancellationToken);
        var previous = ticket.AssignedAgentId;
        if (previous == agentId)
        {
            return;
        }

        if (ticket.RequireStatus().IsInitial)
        {
            ticket.Assign(agentId, ticket.OrganizationUnitId, _clock.Now, actorUserId: null);
        }
        else
        {
            ticket.Reassign(agentId, ticket.OrganizationUnitId, _clock.Now, actorUserId: null);
        }

        await _tickets.UpdateAsync(ticket, cancellationToken: cancellationToken);
        await SaveAsync(cancellationToken);
        await Orchestrator().OnAssignmentChangedAsync(ToContext(ticket), previous, cancellationToken);
    }

    protected virtual async Task CommentAsync(Ticket ticket, TicketAutomationAction action, CancellationToken cancellationToken)
    {
        var isFirst = !action.CommentIsInternal && ticket.FirstRespondedAt == null;
        ticket.AddComment(
            _guidGenerator.Create(),
            HelpDeskMessageSenderKind.Operator,
            action.CommentBody!,
            action.CommentIsInternal,
            _clock.Now,
            authorUserId: null,
            isFirstPublicReply: isFirst);
        await _tickets.UpdateAsync(ticket, cancellationToken: cancellationToken);
        await SaveAsync(cancellationToken);
        var comment = ticket.Comments.Last();
        await Orchestrator().OnCommentAddedAsync(ToContext(ticket), comment.Id, action.CommentIsInternal, cancellationToken);
    }

    protected virtual async Task SetFieldAsync(Ticket ticket, TicketAutomationAction action, CancellationToken cancellationToken)
    {
        var field = action.SetField!.Value;
        var previous = TicketAutomationMatcher.ReadField(TicketAutomationFacts.FromTicket(ticket, TicketAutomationTriggerKind.FieldChanged), field);
        switch (field)
        {
            case TicketAutomationField.Priority:
                if (!Enum.TryParse<TicketPriority>(action.SetFieldValue, true, out var priority))
                {
                    throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid).WithData("Field", field.ToString());
                }

                ticket.SetPriority(priority, _clock.Now, actorUserId: null);
                break;
            case TicketAutomationField.Subject:
                ticket.SetSubject(action.SetFieldValue!);
                break;
            case TicketAutomationField.Description:
                ticket.SetDescription(action.SetFieldValue!);
                break;
            case TicketAutomationField.Project:
                ticket.SetProjectCategory(ParseGuid(action.SetFieldValue, field), ticket.CategoryId);
                break;
            case TicketAutomationField.Category:
                ticket.SetProjectCategory(ticket.ProjectId, ParseGuid(action.SetFieldValue, field));
                break;
            case TicketAutomationField.Assignee:
                await AssignAsync(ticket, ParseGuid(action.SetFieldValue, field) ?? throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid), cancellationToken);
                return;
            case TicketAutomationField.WorkflowStatus:
                await TransitionAsync(ticket, ParseGuid(action.SetFieldValue, field) ?? throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid), cancellationToken);
                return;
            default:
                throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid).WithData("Field", field.ToString());
        }

        var current = TicketAutomationMatcher.ReadField(TicketAutomationFacts.FromTicket(ticket, TicketAutomationTriggerKind.FieldChanged), field);
        if (string.Equals(previous, current, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await _tickets.UpdateAsync(ticket, cancellationToken: cancellationToken);
        await SaveAsync(cancellationToken);
        await EvaluateAsync(new TicketAutomationSignal
        {
            TicketId = ticket.Id,
            Trigger = TicketAutomationTriggerKind.FieldChanged,
            ChangedField = field,
            PreviousValue = previous,
            CurrentValue = current
        }, cancellationToken);
    }

    protected virtual async Task NotifyAsync(Ticket ticket, TicketAutomationAction action, CancellationToken cancellationToken)
    {
        Guid? assignee = action.NotifyAudience switch
        {
            TicketAutomationNotifyAudience.Assignee => ticket.AssignedAgentId,
            TicketAutomationNotifyAudience.User => action.NotifyUserId,
            _ => null
        };
        Guid? requester = action.NotifyAudience == TicketAutomationNotifyAudience.Requester ? ticket.RequesterUserId : null;
        await _notifications.DispatchAsync(new TicketNotificationContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            ProjectId = ticket.ProjectId,
            TicketNumber = ticket.Number,
            EventName = TicketingNotificationEventCatalog.Automation,
            Priority = ticket.Priority,
            AssigneeId = assignee,
            RequesterUserId = requester,
            OrganizationUnitId = ticket.OrganizationUnitId,
            Message = action.NotifyMessage
        }, cancellationToken);
    }

    protected virtual async Task BindAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (ticket.TryGetBoundStatus() != null)
        {
            return;
        }

        var workflow = await _workflows.FindByStatusIdAsync(ticket.WorkflowStatusId, cancellationToken);
        if (workflow == null)
        {
            throw new BusinessException(TicketingErrorCodes.WorkflowStatusUnbound);
        }

        ticket.Bind(workflow);
    }

    protected virtual ITicketAutomationOrchestrator Orchestrator() =>
        LazyServiceProvider?.LazyGetRequiredService<ITicketAutomationOrchestrator>()
        ?? throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid).WithData("Missing", nameof(ITicketAutomationOrchestrator));

    protected virtual async Task WriteRunAsync(
        TicketAutomationRule rule,
        Ticket ticket,
        TicketAutomationFacts facts,
        TicketAutomationRunOutcome outcome,
        int depth,
        Guid chainId,
        string? message,
        DateTime started,
        int actionsApplied,
        CancellationToken cancellationToken)
    {
        var run = new TicketAutomationRuleRun(
            _guidGenerator.Create(),
            ticket.TenantId,
            rule.Id,
            ticket.Id,
            facts.Trigger,
            outcome,
            depth,
            chainId,
            message,
            started,
            _clock.Now,
            actionsApplied);
        await _runs.InsertAsync(run, autoSave: false, cancellationToken: cancellationToken);
    }

    protected virtual async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (_unitOfWorkManager.Current != null)
        {
            await _unitOfWorkManager.Current.SaveChangesAsync(cancellationToken);
        }
    }

    protected virtual Guid? ParseGuid(string? value, TicketAutomationField field)
    {
        if (!Guid.TryParse(value, out var id) || id == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.AutomationRuleInvalid).WithData("Field", field.ToString());
        }

        return id;
    }

    protected virtual TicketAutomationContext ToContext(Ticket ticket) => new()
    {
        TicketId = ticket.Id,
        TenantId = ticket.TenantId,
        TicketNumber = ticket.Number,
        ProjectId = ticket.ProjectId,
        CategoryId = ticket.CategoryId,
        OrganizationUnitId = ticket.OrganizationUnitId,
        AssignedAgentId = ticket.AssignedAgentId,
        RequesterUserId = ticket.RequesterUserId,
        PrimaryChatSessionId = ticket.PrimaryChatSessionId,
        Priority = ticket.Priority,
        WorkflowStatusId = ticket.WorkflowStatusId,
        Subject = ticket.Subject,
        CreatedAt = ticket.CreationTime == default ? _clock.Now : ticket.CreationTime
    };
}
