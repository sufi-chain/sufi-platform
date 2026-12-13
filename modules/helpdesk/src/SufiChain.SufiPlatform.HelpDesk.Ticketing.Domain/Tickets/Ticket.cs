using System.Globalization;
using System.Text.Json;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.ETOs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// Support ticket aggregate root. Owns comments and the append-only event timeline.
/// State transitions are guarded here; <c>TicketManager</c> orchestrates
/// cross-aggregate concerns and is the only caller app services use indirectly.
/// </summary>
public class Ticket : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Number { get; protected set; } = string.Empty;
    public string Subject { get; protected set; } = string.Empty;
    public string Description { get; protected set; } = string.Empty;

    public Guid? RequesterUserId { get; protected set; }
    public string? RequesterContact { get; protected set; }

    public Guid WorkflowStatusId { get; protected set; }

    /// <summary>Lexicographic board order. Null until the board assigns a rank.</summary>
    public string? BoardRank { get; protected set; }

    public DateTime? DueDate { get; protected set; }

    /// <summary>
    /// Search text for labels. Tag links stay the source of truth.
    /// Each name is wrapped with a unit separator so one label does not match a longer one.
    /// </summary>
    public string? LabelNames { get; protected set; }

    private TicketWorkflow? _workflow;
    private TicketWorkflowStatus? _boundStatus;
    private readonly List<TicketStatusHistory> _pendingStatusHistory = new();
    public TicketPriority Priority { get; protected set; }
    public TicketChannelOrigin ChannelOrigin { get; protected set; }

    public Guid? ProjectId { get; protected set; }

    private bool _projectMoved;

    private Guid? _projectMovedFrom;

    /// <summary>True after this instance leaves a project, until the realtime handler copies the move.</summary>
    internal bool HasProjectMove => _projectMoved;

    /// <summary>Project this instance left. Null is the no-project board.</summary>
    internal Guid? ProjectMovedFrom => _projectMovedFrom;

    internal void ClearProjectMove()
    {
        _projectMoved = false;
        _projectMovedFrom = null;
    }

    public Guid? IssueTypeId { get; protected set; }

    public Guid? ParentTicketId { get; protected set; }

    public Guid? CustomFieldFormRecordId { get; protected set; }

    public Guid? SprintId { get; protected set; }

    public decimal? StoryPoints { get; protected set; }

    public int? OriginalEstimateMinutes { get; protected set; }
    public Guid? CategoryId { get; protected set; }
    public Guid? OrganizationUnitId { get; protected set; }

    /// <summary>Organization unit the requester picked during intake. Routing may still set <see cref="OrganizationUnitId"/>.</summary>
    public Guid? IntakeOrganizationUnitId { get; protected set; }

    public Guid? IntakeFormDefinitionId { get; protected set; }

    public Guid? IntakeFormRecordId { get; protected set; }

    /// <summary>Snapshot of intake labels and form answers taken when the ticket was created.</summary>
    public string? IntakeAnswersJson { get; protected set; }
    public Guid? WorkQueueId { get; protected set; }
    public Guid? AssignedAgentId { get; protected set; }
    public Guid? PrimaryChatSessionId { get; protected set; }

    // SLA snapshot
    public DateTime? ResponseDueAt { get; protected set; }
    public DateTime? ResolutionDueAt { get; protected set; }
    public DateTime? FirstRespondedAt { get; protected set; }
    public DateTime? ResolvedAt { get; protected set; }
    public DateTime? ClosedAt { get; protected set; }
    public TicketSlaStatus SlaStatus { get; protected set; } = TicketSlaStatus.OnTrack;
    public DateTime? SlaPausedSinceAt { get; protected set; }
    public long PausedDurationTicks { get; protected set; }

    /// <summary>Minutes still expected. Null until someone sets an estimate. Work logs store the actual minutes.</summary>
    public int? RemainingEstimateMinutes { get; protected set; }

    /// <summary>Sum of work-log minutes. The work-log rows stay the source of truth for user and date.</summary>
    public int TimeSpentMinutes { get; protected set; }

    public virtual ICollection<TicketComment> Comments { get; protected set; } = new List<TicketComment>();
    public virtual ICollection<TicketEvent> Events { get; protected set; } = new List<TicketEvent>();

    protected Ticket()
    {
    }

    public Ticket(
        Guid id,
        string number,
        string subject,
        string description,
        TicketPriority priority,
        Guid? requesterUserId,
        string? requesterContact,
        Guid? tenantId,
        TicketWorkflow workflow,
        Guid? projectId = null,
        Guid? categoryId = null,
        Guid? primaryChatSessionId = null,
        TicketChannelOrigin channelOrigin = TicketChannelOrigin.Unknown)
        : base(id)
    {
        TenantId = tenantId;
        Number = Check.NotNullOrWhiteSpace(number, nameof(number), TicketingConsts.MaxTicketNumberLength);
        Subject = Check.NotNullOrWhiteSpace(subject, nameof(subject), TicketingConsts.MaxSubjectLength);
        Description = Check.NotNullOrWhiteSpace(description, nameof(description), TicketingConsts.MaxDescriptionLength);
        Priority = priority;
        RequesterUserId = requesterUserId;
        RequesterContact = requesterContact;
        ProjectId = projectId;
        CategoryId = categoryId;
        PrimaryChatSessionId = primaryChatSessionId;
        ChannelOrigin = channelOrigin;
        var initial = workflow.InitialStatus;
        WorkflowStatusId = initial.Id;
        _workflow = workflow;
        _boundStatus = initial;

        var createdAt = DateTime.UtcNow;
        AddEvent(TicketEventType.Created, createdAt);
        AddPendingStatusHistory(new TicketStatusHistory(Guid.NewGuid(), tenantId, Id, null, initial.Id, createdAt, null));
        AddDistributedEvent(ToEto<TicketCreatedEto>());
    }

    public virtual TicketWorkflowStatus? TryGetBoundStatus() =>
        _boundStatus != null && _boundStatus.Id == WorkflowStatusId ? _boundStatus : null;

    public virtual void BindStatus(TicketWorkflowStatus status)
    {
        if (status.Id != WorkflowStatusId)
        {
            throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound)
                .WithData("StatusId", WorkflowStatusId);
        }

        _boundStatus = status;
    }

    public virtual void Bind(TicketWorkflow workflow)
    {
        var status = workflow.FindStatus(WorkflowStatusId)
            ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound)
                .WithData("StatusId", WorkflowStatusId);
        _workflow = workflow;
        _boundStatus = status;
    }

    public virtual TicketWorkflowStatus RequireStatus() =>
        TryGetBoundStatus() ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusUnbound);

    public virtual TicketWorkflow RequireWorkflow() =>
        _workflow ?? throw new BusinessException(TicketingErrorCodes.WorkflowStatusUnbound);

    public virtual bool IsTerminal
    {
        get
        {
            var status = RequireStatus();
            return status.IsFinal || status.IsCancelled;
        }
    }

    public virtual bool IsWaiting => RequireStatus().PausesSla;

    public virtual IReadOnlyList<TicketStatusHistory> PendingStatusHistory => _pendingStatusHistory;

    public virtual void AddPendingStatusHistory(TicketStatusHistory history) => _pendingStatusHistory.Add(history);

    public virtual IReadOnlyList<TicketStatusHistory> ConsumePendingStatusHistory()
    {
        var copy = _pendingStatusHistory.ToList();
        _pendingStatusHistory.Clear();
        return copy;
    }

    public virtual void SetBoardRank(string? boardRank)
    {
        BoardRank = string.IsNullOrWhiteSpace(boardRank)
            ? null
            : Check.Length(boardRank.Trim(), nameof(boardRank), TicketingConsts.MaxBoardRankLength);
    }

    public virtual void SetDueDate(DateTime? dueDate) => DueDate = dueDate;

    public virtual void SetLabelNames(IEnumerable<string>? names) => LabelNames = TicketJqlLabels.Pack(names);

    public virtual void SetSubject(string subject)
    {
        EnsureNotTerminal();
        Subject = Check.NotNullOrWhiteSpace(subject, nameof(subject), TicketingConsts.MaxSubjectLength);
    }

    public virtual void SetDescription(string description)
    {
        EnsureNotTerminal();
        Description = Check.NotNullOrWhiteSpace(description, nameof(description), TicketingConsts.MaxDescriptionLength);
    }

    public virtual void SetProjectCategory(Guid? projectId, Guid? categoryId)
    {
        EnsureNotTerminal();
        MoveProject(projectId);
        CategoryId = categoryId;
    }

    /// <summary>
    /// Records the first project this instance leaves. A later move in the same unit of work keeps that original project.
    /// </summary>
    private void MoveProject(Guid? projectId)
    {
        if (ProjectId == projectId)
        {
            return;
        }

        var previous = ProjectId;
        if (!_projectMoved)
        {
            _projectMovedFrom = previous;
            _projectMoved = true;
        }

        ProjectId = projectId;
        AddDistributedEvent(ToEto<TicketMovedEto>(eto =>
        {
            eto.LeftProject = true;
            eto.PreviousProjectId = previous;
            eto.FromRank = BoardRank;
            eto.ToRank = BoardRank;
            eto.PreviousWorkflowStatusId = WorkflowStatusId;
        }));
    }

    public virtual void SetIssueType(Guid? issueTypeId)
    {
        EnsureNotTerminal();
        IssueTypeId = issueTypeId;
    }

    public virtual void SetParent(Guid? parentTicketId)
    {
        EnsureNotTerminal();
        if (parentTicketId == Id)
        {
            throw new BusinessException(TicketingErrorCodes.IssueParentCycle)
                .WithData("TicketId", Id);
        }

        ParentTicketId = parentTicketId;
    }

    public virtual void SetCustomFieldFormRecord(Guid? formRecordId)
    {
        EnsureNotTerminal();
        CustomFieldFormRecordId = formRecordId;
    }

    public virtual void SetRemainingEstimateMinutes(int? minutes)
    {
        if (minutes is < 0)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogMinutesInvalid)
                .WithData("Minutes", minutes);
        }

        RemainingEstimateMinutes = minutes;
    }

    public virtual void SetTimeSpentMinutes(int minutes)
    {
        if (minutes < 0)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogMinutesInvalid)
                .WithData("Minutes", minutes);
        }

        TimeSpentMinutes = minutes;
    }

    public virtual void ApplyIntake(
        Guid? projectId,
        Guid? organizationUnitId,
        Guid? categoryId,
        Guid? formDefinitionId,
        Guid? formRecordId,
        string? answersJson)
    {
        EnsureNotTerminal();
        if (!string.IsNullOrEmpty(answersJson) && answersJson.Length > TicketingConsts.MaxIntakeAnswersJsonLength)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeAnswerRejected)
                .WithData("reason", "Length");
        }

        if (projectId.HasValue)
        {
            MoveProject(projectId);
        }

        if (categoryId.HasValue)
        {
            CategoryId = categoryId;
        }

        IntakeOrganizationUnitId = organizationUnitId;
        IntakeFormDefinitionId = formDefinitionId;
        IntakeFormRecordId = formRecordId;
        IntakeAnswersJson = string.IsNullOrWhiteSpace(answersJson) ? null : answersJson;
    }

    // ----- SLA snapshot mutation (called by SLA engine / scanner) -----

    public virtual void SetSlaDueDates(DateTime? responseDueAt, DateTime? resolutionDueAt)
    {
        if (IsTerminal)
        {
            return;
        }

        ResponseDueAt = responseDueAt;
        ResolutionDueAt = resolutionDueAt;
    }

    public virtual void UpdateSlaStatus(TicketSlaStatus status)
    {
        SlaStatus = status;
    }

    public virtual void PauseSla(DateTime occurredAt)
    {
        if (SlaPausedSinceAt != null)
        {
            return;
        }

        SlaPausedSinceAt = occurredAt;
        SlaStatus = TicketSlaStatus.Paused;
    }

    public virtual void ResumeSla(DateTime occurredAt)
    {
        if (SlaPausedSinceAt == null)
        {
            return;
        }

        PausedDurationTicks += (occurredAt - SlaPausedSinceAt.Value).Ticks;
        SlaPausedSinceAt = null;
        SlaStatus = TicketSlaStatus.OnTrack;
    }

    public virtual void SetRequester(Guid? requesterUserId)
    {
        RequesterUserId = requesterUserId is { } id && id != Guid.Empty ? id : null;
    }

    // ----- State machine -----

    public virtual TicketStatusHistory Assign(Guid agentId, Guid? organizationUnitId, DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
    {
        var target = RequireWorkflow().RequireByKey(TicketWorkflowStatusKeys.Assigned);
        var previousAgent = AssignedAgentId;
        var history = Move(target.Id, occurredAt, actorUserId, TicketEventType.Assigned, null, grantedPermissions);
        AssignedAgentId = agentId;
        OrganizationUnitId = organizationUnitId;
        AddDistributedEvent(ToEto<TicketAssignedEto>(eto => eto.PreviousAssigneeId = previousAgent));
        return history;
    }

    public virtual void Reassign(Guid agentId, Guid? organizationUnitId, DateTime occurredAt, Guid? actorUserId = null)
    {
        var status = RequireStatus();
        if (status.IsFinal || status.IsCancelled)
        {
            EnsureNotTerminal();
        }

        if (status.IsInitial)
        {
            throw new BusinessException(TicketingErrorCodes.InvalidStatusTransition)
                .WithData("Current", status.Key)
                .WithData("Target", TicketWorkflowStatusKeys.Assigned);
        }

        var previousAgent = AssignedAgentId;
        AssignedAgentId = agentId;
        OrganizationUnitId = organizationUnitId ?? OrganizationUnitId;

        AddEvent(TicketEventType.Reassigned, occurredAt, actorUserId);
        AddDistributedEvent(ToEto<TicketAssignedEto>(eto => eto.PreviousAssigneeId = previousAgent));
    }

    public virtual TicketStatusHistory Start(DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
        => MoveToKey(TicketWorkflowStatusKeys.InProgress, occurredAt, actorUserId, TicketEventType.StatusChanged, null, grantedPermissions);

    public virtual TicketStatusHistory MarkWaiting(Guid waitingStatusId, DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
    {
        var target = RequireWorkflow().GetStatus(waitingStatusId);
        if (!target.PausesSla)
        {
            throw new BusinessException(TicketingErrorCodes.InvalidStatusTransition)
                .WithData("Target", target.Key);
        }

        return Move(target.Id, occurredAt, actorUserId, TicketEventType.StatusChanged, null, grantedPermissions);
    }

    public virtual TicketStatusHistory Resume(DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
        => MoveToKey(TicketWorkflowStatusKeys.InProgress, occurredAt, actorUserId, TicketEventType.StatusChanged, null, grantedPermissions);

    public virtual TicketStatusHistory Resolve(string resolutionNote, Guid? resolverUserId, DateTime occurredAt, IReadOnlySet<string>? grantedPermissions = null)
    {
        var history = MoveToKey(TicketWorkflowStatusKeys.Resolved, occurredAt, resolverUserId, TicketEventType.Resolved, resolutionNote, grantedPermissions);
        AddDistributedEvent(ToEto<TicketResolvedEto>(eto =>
        {
            eto.ResolverUserId = resolverUserId;
            eto.ResolutionNote = resolutionNote ?? string.Empty;
        }));
        return history;
    }

    /// <summary>
    /// Moves a resolved ticket back to in progress on the default workflow.
    /// Final statuses are rejected by <see cref="EnsureNotTerminal"/>.
    /// </summary>
    public virtual TicketStatusHistory Reopen(DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
        => MoveToKey(TicketWorkflowStatusKeys.InProgress, occurredAt, actorUserId, TicketEventType.Reopened, null, grantedPermissions);

    public virtual TicketStatusHistory Close(DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
    {
        var history = MoveToKey(TicketWorkflowStatusKeys.Closed, occurredAt, actorUserId, TicketEventType.Closed, null, grantedPermissions);
        AddDistributedEvent(ToEto<TicketClosedEto>(eto => eto.ClosedByUserId = actorUserId));
        return history;
    }

    public virtual TicketStatusHistory Cancel(DateTime occurredAt, Guid? actorUserId = null, IReadOnlySet<string>? grantedPermissions = null)
        => MoveToKey(TicketWorkflowStatusKeys.Cancelled, occurredAt, actorUserId, TicketEventType.Cancelled, null, grantedPermissions);

    public virtual TicketStatusHistory TransitionTo(
        Guid toStatusId,
        DateTime occurredAt,
        Guid? actorUserId = null,
        IReadOnlySet<string>? grantedPermissions = null,
        string? screenComment = null,
        IReadOnlyDictionary<string, string?>? screenFields = null,
        IReadOnlyCollection<string>? requiredFieldNames = null)
        => Move(toStatusId, occurredAt, actorUserId, TicketEventType.StatusChanged, null, grantedPermissions, screenComment, screenFields, requiredFieldNames);

    public virtual TicketStatusHistory AdminMoveTo(TicketWorkflowStatus target, DateTime occurredAt, Guid? actorUserId = null)
    {
        var current = RequireStatus();
        var workflow = RequireWorkflow();
        if (workflow.FindStatus(target.Id) == null)
        {
            throw new BusinessException(TicketingErrorCodes.WorkflowStatusNotFound).WithData("StatusId", target.Id);
        }

        ApplyWorkflowStatus(current, target, occurredAt, actorUserId, TicketEventType.StatusChanged, null);
        var history = new TicketStatusHistory(Guid.NewGuid(), TenantId, Id, current.Id, target.Id, occurredAt, actorUserId);
        AddPendingStatusHistory(history);
        return history;
    }

    public virtual void SetPriority(TicketPriority priority, DateTime occurredAt, Guid? actorUserId = null)
    {
        EnsureNotTerminal();
        if (priority == Priority)
        {
            return;
        }

        var previous = Priority;
        Priority = priority;

        AddEvent(TicketEventType.PriorityChanged, occurredAt, actorUserId, new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.PreviousPriority] = previous.ToString(),
            [TicketEventExtraPropertyKeys.NewPriority] = priority.ToString()
        });
    }

    public virtual void ReferToOrganizationUnit(Guid targetOrganizationUnitId, string reason, DateTime occurredAt, Guid? actorUserId = null)
    {
        EnsureNotTerminal();
        var previousOu = OrganizationUnitId;
        OrganizationUnitId = targetOrganizationUnitId;

        AddEvent(TicketEventType.ReferredToOu, occurredAt, actorUserId, new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.Reason] = reason
        });
        AddDistributedEvent(ToEto<TicketReferredToOuEto>(eto =>
        {
            eto.PreviousOrganizationUnitId = previousOu;
            eto.TargetOrganizationUnitId = targetOrganizationUnitId;
            eto.Reason = reason;
        }));
    }

    /// <summary>
    /// Records a routing decision (team / work queue) without assigning an agent.
    /// The ticket stays on its current status until assignment or manual claim.
    /// </summary>
    public virtual void Route(Guid? organizationUnitId, DateTime occurredAt, Guid? actorUserId = null, Guid? workQueueId = null)
    {
        EnsureNotTerminal();
        OrganizationUnitId = organizationUnitId ?? OrganizationUnitId;
        WorkQueueId = workQueueId ?? WorkQueueId;

        AddEvent(TicketEventType.Routed, occurredAt, actorUserId, new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.WorkQueueId] = workQueueId
        });
    }

    public virtual void RecordEscalation(int tier, Guid? newAssigneeId, string reason, DateTime occurredAt, Guid? actorUserId = null)
    {
        EnsureNotTerminal();
        var previousAgent = AssignedAgentId;
        if (newAssigneeId != null)
        {
            AssignedAgentId = newAssigneeId;
        }

        AddEvent(TicketEventType.Escalated, occurredAt, actorUserId, new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.Reason] = reason
        });
        AddDistributedEvent(ToEto<TicketEscalatedEto>(eto =>
        {
            eto.EscalationTier = tier;
            eto.PreviousAssigneeId = previousAgent;
            eto.NewAssigneeId = newAssigneeId;
            eto.Reason = reason;
        }));
    }

    /// <summary>
    /// Records a full invoice payment. A wallet payment has no gateway id.
    /// A second call, a different invoice, or any call after a refund leaves the timeline unchanged.
    /// </summary>
    public virtual bool TryMarkInvoicePaid(
        Guid invoiceId,
        string externalReference,
        decimal paidAmount,
        string currencyCode,
        DateTime occurredAt,
        Guid? paymentRequestId)
    {
        if (invoiceId == Guid.Empty ||
            paymentRequestId == Guid.Empty ||
            paidAmount <= 0 ||
            string.IsNullOrWhiteSpace(externalReference) ||
            string.IsNullOrWhiteSpace(currencyCode))
        {
            return false;
        }

        var state = ReadPaymentState();
        if (state is TicketPaymentStates.Paid or TicketPaymentStates.Refunded)
        {
            return false;
        }

        var incomingInvoiceId = invoiceId.ToString("D");
        var paymentId = paymentRequestId?.ToString("D");
        this.SetProperty(TicketPaymentProperties.State, TicketPaymentStates.Paid);
        this.SetProperty(TicketPaymentProperties.InvoiceId, incomingInvoiceId);
        this.SetProperty(TicketPaymentProperties.ExternalReference, externalReference);
        this.SetProperty(TicketPaymentProperties.CurrencyCode, currencyCode);
        if (paymentId is null)
        {
            this.RemoveProperty(TicketPaymentProperties.PaymentRequestId);
        }
        else
        {
            this.SetProperty(TicketPaymentProperties.PaymentRequestId, paymentId);
        }

        var extra = new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.InvoiceId] = incomingInvoiceId,
            [TicketEventExtraPropertyKeys.ExternalReference] = externalReference,
            [TicketEventExtraPropertyKeys.PaidAmount] = paidAmount.ToString(CultureInfo.InvariantCulture)
        };
        if (paymentId is not null)
        {
            extra[TicketEventExtraPropertyKeys.PaymentRequestId] = paymentId;
        }

        AddEvent(TicketEventType.InvoicePaid, occurredAt, extraProperties: extra);
        if (ReadCorrelatedDeferredPaidEventId(invoiceId, externalReference, currencyCode, paymentRequestId) is not null)
        {
            ClearDeferredPaid();
        }

        return true;
    }

    /// <summary>
    /// Stores a full payment that cannot be applied yet. The ticket stays unpaid.
    /// The same event id is a no-op. A later paid or refund delivery applies it.
    /// </summary>
    public virtual bool TryDeferInvoicePaid(
        Guid eventId,
        Guid invoiceId,
        string externalReference,
        decimal paidAmount,
        string currencyCode,
        DateTime occurredAt,
        Guid? paymentRequestId)
    {
        if (eventId == Guid.Empty ||
            invoiceId == Guid.Empty ||
            paymentRequestId == Guid.Empty ||
            paidAmount <= 0 ||
            string.IsNullOrWhiteSpace(externalReference) ||
            string.IsNullOrWhiteSpace(currencyCode))
        {
            return false;
        }

        if (ReadPaymentState() is TicketPaymentStates.Paid or TicketPaymentStates.Refunded)
        {
            return false;
        }

        if (ReadGuid(TicketPaymentProperties.DeferredPaidEventId) == eventId)
        {
            return false;
        }

        this.SetProperty(TicketPaymentProperties.DeferredPaidEventId, eventId.ToString("D"));
        this.SetProperty(TicketPaymentProperties.DeferredPaidInvoiceId, invoiceId.ToString("D"));
        this.SetProperty(TicketPaymentProperties.DeferredPaidReference, externalReference);
        this.SetProperty(TicketPaymentProperties.DeferredPaidAmount, paidAmount.ToString(CultureInfo.InvariantCulture));
        this.SetProperty(TicketPaymentProperties.DeferredPaidCurrency, currencyCode);
        this.SetProperty(TicketPaymentProperties.DeferredPaidOccurredAt, occurredAt.ToString("o", CultureInfo.InvariantCulture));
        if (paymentRequestId is Guid paymentId)
        {
            this.SetProperty(TicketPaymentProperties.DeferredPaidPaymentRequestId, paymentId.ToString("D"));
        }
        else
        {
            this.RemoveProperty(TicketPaymentProperties.DeferredPaidPaymentRequestId);
        }

        return true;
    }

    /// <summary>
    /// Applies a deferred full payment when it is the invoice this delivery is about.
    /// </summary>
    public virtual bool TryApplyDeferredInvoicePaid(Guid invoiceId, string externalReference, string currencyCode, Guid? paymentRequestId)
    {
        if (ReadGuid(TicketPaymentProperties.DeferredPaidEventId) is null)
        {
            return false;
        }

        if (!DeferredMatches(
                TicketPaymentProperties.DeferredPaidInvoiceId,
                TicketPaymentProperties.DeferredPaidReference,
                TicketPaymentProperties.DeferredPaidCurrency,
                TicketPaymentProperties.DeferredPaidPaymentRequestId,
                invoiceId,
                externalReference,
                currencyCode,
                paymentRequestId))
        {
            return false;
        }

        if (!decimal.TryParse(ReadExtra(TicketPaymentProperties.DeferredPaidAmount), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ||
            !DateTime.TryParse(ReadExtra(TicketPaymentProperties.DeferredPaidOccurredAt), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var occurredAt))
        {
            return false;
        }

        return TryMarkInvoicePaid(invoiceId, externalReference, amount, currencyCode, occurredAt, paymentRequestId);
    }

    public virtual Guid? ReadDeferredPaidEventId() => ReadGuid(TicketPaymentProperties.DeferredPaidEventId);

    /// <summary>
    /// Deferred paid event that is this invoice, reference, and payment.
    /// A different identity stays stored and must not be receipted.
    /// Hyphenated and compact forms of the same ticket reference match.
    /// </summary>
    public virtual Guid? ReadCorrelatedDeferredPaidEventId(
        Guid invoiceId,
        string externalReference,
        string currencyCode,
        Guid? paymentRequestId)
    {
        if (ReadGuid(TicketPaymentProperties.DeferredPaidEventId) is not Guid eventId)
        {
            return null;
        }

        return DeferredMatches(
                TicketPaymentProperties.DeferredPaidInvoiceId,
                TicketPaymentProperties.DeferredPaidReference,
                TicketPaymentProperties.DeferredPaidCurrency,
                TicketPaymentProperties.DeferredPaidPaymentRequestId,
                invoiceId,
                externalReference,
                currencyCode,
                paymentRequestId)
            ? eventId
            : null;
    }

    public virtual IReadOnlyList<Guid> ReadDeferredRefundEventIds() =>
        ReadDeferredRefunds().Select(item => item.EventId).ToList();

    /// <summary>
    /// Stores a correlated refund that arrived before the ticket was paid.
    /// Every distinct event stays. A second refund does not replace an earlier one.
    /// The timeline stays unchanged until a paid marker for that invoice commits.
    /// </summary>
    public virtual bool TryDeferInvoiceRefund(
        Guid eventId,
        Guid invoiceId,
        string externalReference,
        Guid? paymentRequestId,
        string currencyCode,
        decimal refundedAmount,
        DateTime occurredAt)
    {
        if (eventId == Guid.Empty ||
            invoiceId == Guid.Empty ||
            paymentRequestId == Guid.Empty ||
            refundedAmount <= 0 ||
            string.IsNullOrWhiteSpace(externalReference) ||
            string.IsNullOrWhiteSpace(currencyCode))
        {
            return false;
        }

        if (string.Equals(ReadPaymentState(), TicketPaymentStates.Refunded, StringComparison.Ordinal))
        {
            return false;
        }

        var pending = ReadDeferredRefunds();
        if (pending.Any(item => item.EventId == eventId))
        {
            return false;
        }

        pending.Add(new DeferredInvoiceRefund
        {
            EventId = eventId,
            InvoiceId = invoiceId,
            Reference = externalReference,
            PaymentRequestId = paymentRequestId,
            Currency = currencyCode,
            Amount = refundedAmount,
            OccurredAt = occurredAt
        });
        WriteDeferredRefunds(pending);
        return true;
    }

    /// <summary>
    /// Appends every deferred refund that matches the paid invoice, reference, and payment.
    /// Refunds for a different invoice or payment stay pending.
    /// </summary>
    public virtual IReadOnlyList<Guid> ApplyCorrelatedDeferredRefunds()
    {
        var pending = ReadDeferredRefunds();
        if (pending.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var applied = new List<Guid>();
        var remaining = new List<DeferredInvoiceRefund>();
        foreach (var item in pending)
        {
            var paymentRequestId = item.PaymentRequestId ?? Guid.Empty;
            if (TryMarkInvoiceRefunded(
                    item.InvoiceId,
                    item.Reference,
                    paymentRequestId,
                    item.Currency,
                    item.Amount,
                    item.OccurredAt))
            {
                applied.Add(item.EventId);
                continue;
            }

            remaining.Add(item);
        }

        if (applied.Count > 0)
        {
            WriteDeferredRefunds(remaining);
        }

        return applied;
    }

    /// <summary>
    /// Records a full refund of the invoice that marked this ticket paid.
    /// Earlier timeline rows stay. A ticket that is not paid, or that does not match
    /// this invoice, payment, currency, and positive amount, is left unchanged.
    /// </summary>
    public virtual bool TryMarkInvoiceRefunded(
        Guid invoiceId,
        string externalReference,
        Guid paymentRequestId,
        string currencyCode,
        decimal refundedAmount,
        DateTime occurredAt)
    {
        if (invoiceId == Guid.Empty ||
            paymentRequestId == Guid.Empty ||
            refundedAmount <= 0 ||
            string.IsNullOrWhiteSpace(externalReference) ||
            string.IsNullOrWhiteSpace(currencyCode))
        {
            return false;
        }

        if (!string.Equals(ReadPaymentState(), TicketPaymentStates.Paid, StringComparison.Ordinal))
        {
            return false;
        }

        var invoiceText = invoiceId.ToString("D");
        var paymentText = paymentRequestId.ToString("D");
        if (!string.Equals(ReadInvoiceId(), invoiceText, StringComparison.Ordinal) ||
            !SameTicketReference(ReadExtra(TicketPaymentProperties.ExternalReference), externalReference) ||
            !string.Equals(ReadExtra(TicketPaymentProperties.PaymentRequestId), paymentText, StringComparison.Ordinal) ||
            !string.Equals(ReadExtra(TicketPaymentProperties.CurrencyCode), currencyCode, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        this.SetProperty(TicketPaymentProperties.State, TicketPaymentStates.Refunded);
        AddEvent(TicketEventType.InvoiceRefunded, occurredAt, extraProperties: new ExtraPropertyDictionary
        {
            [TicketEventExtraPropertyKeys.InvoiceId] = invoiceText,
            [TicketEventExtraPropertyKeys.ExternalReference] = externalReference,
            [TicketEventExtraPropertyKeys.RefundedAmount] = refundedAmount.ToString(CultureInfo.InvariantCulture),
            [TicketEventExtraPropertyKeys.PaymentRequestId] = paymentText
        });
        return true;
    }

    /// <summary>
    /// True when the ticket already records this invoice, reference, currency, and payment.
    /// Another invoice for the same ticket is a different payment.
    /// </summary>
    public virtual bool MatchesRecordedInvoicePayment(
        Guid invoiceId,
        string externalReference,
        string currencyCode,
        Guid? paymentRequestId)
    {
        if (ReadPaymentState() is not (TicketPaymentStates.Paid or TicketPaymentStates.Refunded))
        {
            return false;
        }

        if (invoiceId == Guid.Empty || paymentRequestId == Guid.Empty)
        {
            return false;
        }

        return string.Equals(ReadInvoiceId(), invoiceId.ToString("D"), StringComparison.Ordinal) &&
               SameTicketReference(ReadExtra(TicketPaymentProperties.ExternalReference), externalReference) &&
               string.Equals(ReadExtra(TicketPaymentProperties.CurrencyCode), currencyCode, StringComparison.OrdinalIgnoreCase) &&
               ReadGuid(TicketPaymentProperties.PaymentRequestId) == paymentRequestId;
    }

    /// <summary>
    /// Drops a deferred paid marker that is this same payment. A different invoice stays deferred.
    /// </summary>
    public virtual void DiscardCorrelatedDeferredPaid(
        Guid invoiceId,
        string externalReference,
        string currencyCode,
        Guid? paymentRequestId)
    {
        if (ReadCorrelatedDeferredPaidEventId(invoiceId, externalReference, currencyCode, paymentRequestId) is not null)
        {
            ClearDeferredPaid();
        }
    }

    public virtual string? ReadPaymentState() => ReadExtra(TicketPaymentProperties.State);

    public virtual string? ReadInvoiceId()
    {
        var raw = ReadExtra(TicketPaymentProperties.InvoiceId);
        return Guid.TryParse(raw, out var invoiceId) ? invoiceId.ToString("D") : raw;
    }

    private bool DeferredMatches(
        string invoiceKey,
        string referenceKey,
        string currencyKey,
        string paymentKey,
        Guid invoiceId,
        string externalReference,
        string currencyCode,
        Guid? paymentRequestId)
    {
        var storedPayment = ReadGuid(paymentKey);
        return ReadGuid(invoiceKey) == invoiceId &&
               SameTicketReference(ReadExtra(referenceKey), externalReference) &&
               string.Equals(ReadExtra(currencyKey), currencyCode, StringComparison.OrdinalIgnoreCase) &&
               storedPayment == paymentRequestId;
    }

    private static bool SameTicketReference(string? left, string? right)
    {
        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return true;
        }

        return HelpDeskTicketInvoiceReference.TryParse(left, out var leftTicket) &&
               HelpDeskTicketInvoiceReference.TryParse(right, out var rightTicket) &&
               leftTicket == rightTicket;
    }

    private List<DeferredInvoiceRefund> ReadDeferredRefunds()
    {
        var json = ReadExtra(TicketPaymentProperties.DeferredRefunds);
        if (!string.IsNullOrWhiteSpace(json))
        {
            return JsonSerializer.Deserialize<List<DeferredInvoiceRefund>>(json) ?? new List<DeferredInvoiceRefund>();
        }

        var eventId = ReadGuid(TicketPaymentProperties.DeferredRefundEventId);
        var invoiceId = ReadGuid(TicketPaymentProperties.DeferredRefundInvoiceId);
        var reference = ReadExtra(TicketPaymentProperties.DeferredRefundReference);
        var currency = ReadExtra(TicketPaymentProperties.DeferredRefundCurrency);
        if (eventId is null ||
            invoiceId is null ||
            string.IsNullOrWhiteSpace(reference) ||
            string.IsNullOrWhiteSpace(currency) ||
            !decimal.TryParse(ReadExtra(TicketPaymentProperties.DeferredRefundAmount), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ||
            !DateTime.TryParse(ReadExtra(TicketPaymentProperties.DeferredRefundOccurredAt), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var occurredAt))
        {
            return new List<DeferredInvoiceRefund>();
        }

        return
        [
            new DeferredInvoiceRefund
            {
                EventId = eventId.Value,
                InvoiceId = invoiceId.Value,
                Reference = reference,
                PaymentRequestId = ReadGuid(TicketPaymentProperties.DeferredRefundPaymentRequestId),
                Currency = currency,
                Amount = amount,
                OccurredAt = occurredAt
            }
        ];
    }

    private void WriteDeferredRefunds(List<DeferredInvoiceRefund> items)
    {
        if (items.Count == 0)
        {
            this.RemoveProperty(TicketPaymentProperties.DeferredRefunds);
        }
        else
        {
            this.SetProperty(TicketPaymentProperties.DeferredRefunds, JsonSerializer.Serialize(items));
        }

        this.RemoveProperty(TicketPaymentProperties.DeferredRefundEventId);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundInvoiceId);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundReference);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundAmount);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundCurrency);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundOccurredAt);
        this.RemoveProperty(TicketPaymentProperties.DeferredRefundPaymentRequestId);
    }

    private void ClearDeferredPaid()
    {
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidEventId);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidInvoiceId);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidReference);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidAmount);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidCurrency);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidOccurredAt);
        this.RemoveProperty(TicketPaymentProperties.DeferredPaidPaymentRequestId);
    }

    private Guid? ReadGuid(string key)
    {
        var raw = ReadExtra(key);
        return Guid.TryParse(raw, out var value) && value != Guid.Empty ? value : null;
    }

    private string? ReadExtra(string key)
    {
        ExtraProperties.TryGetValue(key, out var value);
        return value switch
        {
            null => null,
            string text => text,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            JsonElement element => element.ToString(),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture)
        };
    }

    // ----- Comments -----

    public virtual TicketComment AddComment(
        Guid commentId,
        HelpDeskMessageSenderKind senderKind,
        string body,
        bool isInternalNote,
        DateTime occurredAt,
        Guid? authorUserId = null,
        bool isFirstPublicReply = false)
    {
        if (IsTerminal && !isInternalNote)
        {
            throw new BusinessException(TicketingErrorCodes.TicketAlreadyClosed);
        }

        var comment = new TicketComment(commentId, Id, senderKind, body, isInternalNote, authorUserId);
        Comments.Add(comment);

        if (isFirstPublicReply && !isInternalNote && FirstRespondedAt == null)
        {
            FirstRespondedAt = occurredAt;
        }

        AddEvent(isInternalNote ? TicketEventType.NoteAdded : TicketEventType.Replied, occurredAt, authorUserId);

        if (!isInternalNote)
        {
            AddDistributedEvent(ToEto<TicketRepliedEto>(eto =>
            {
                eto.CommentId = commentId;
                eto.AuthorUserId = authorUserId;
                eto.IsPublicReply = true;
            }));
        }

        return comment;
    }

    public virtual TicketComment GetComment(Guid commentId)
    {
        return Comments.FirstOrDefault(x => x.Id == commentId)
            ?? throw new BusinessException(TicketingErrorCodes.CommentNotFound)
                .WithData("CommentId", commentId);
    }

    // ----- Event timeline -----

    public virtual TicketEvent AddEvent(
        TicketEventType eventType,
        DateTime occurredAt,
        Guid? actorUserId = null,
        ExtraPropertyDictionary? extraProperties = null)
    {
        var evt = new TicketEvent(Guid.NewGuid(), Id, eventType, occurredAt, actorUserId, extraProperties);
        Events.Add(evt);
        return evt;
    }

    public virtual void EnsureNotTerminal()
    {
        var status = RequireStatus();
        if (status.IsFinal && !status.IsCancelled)
        {
            throw new BusinessException(TicketingErrorCodes.TicketAlreadyClosed);
        }

        if (status.IsCancelled || (status.IsFinal && status.IsCancelled))
        {
            throw new BusinessException(TicketingErrorCodes.TicketAlreadyCancelled);
        }
    }

    internal virtual void ApplyWorkflowStatus(
        TicketWorkflowStatus current,
        TicketWorkflowStatus target,
        DateTime occurredAt,
        Guid? actorUserId,
        TicketEventType eventType,
        string? resolutionNote)
    {
        var previousId = WorkflowStatusId;
        if (target.PausesSla)
        {
            PauseSla(occurredAt);
        }
        else if (current.PausesSla || target.StopsSla || target.IsCancelled)
        {
            if (SlaPausedSinceAt != null)
            {
                ResumeSla(occurredAt);
            }
        }

        if (target.StopsSla && !target.IsFinal)
        {
            ResolvedAt = occurredAt;
            ResolutionDueAt = null;
        }

        if (current.StopsSla && !current.IsFinal && !target.StopsSla && !target.IsFinal && !target.IsCancelled)
        {
            ResolvedAt = null;
        }

        if (target.IsFinal && !target.IsCancelled)
        {
            ClosedAt = occurredAt;
            ResponseDueAt = null;
            ResolutionDueAt = null;
        }

        if (target.IsCancelled)
        {
            ResponseDueAt = null;
            ResolutionDueAt = null;
        }

        WorkflowStatusId = target.Id;
        _boundStatus = target;

        ExtraPropertyDictionary? extra = null;
        if (!string.IsNullOrWhiteSpace(resolutionNote))
        {
            extra = new ExtraPropertyDictionary
            {
                [TicketEventExtraPropertyKeys.Reason] = resolutionNote
            };
        }

        var timeline = AddEvent(eventType, occurredAt, actorUserId, extra);
        timeline.SetStatusIds(previousId, target.Id);
        AddDistributedEvent(ToEto<TicketStatusChangedEto>(eto =>
        {
            eto.PreviousWorkflowStatusId = previousId;
            eto.NewWorkflowStatusId = target.Id;
        }));
    }

    protected virtual TicketStatusHistory MoveToKey(
        string key,
        DateTime occurredAt,
        Guid? actorUserId,
        TicketEventType eventType,
        string? resolutionNote,
        IReadOnlySet<string>? grantedPermissions)
        => Move(RequireWorkflow().RequireByKey(key).Id, occurredAt, actorUserId, eventType, resolutionNote, grantedPermissions);

    protected virtual TicketStatusHistory Move(
        Guid toStatusId,
        DateTime occurredAt,
        Guid? actorUserId,
        TicketEventType eventType,
        string? resolutionNote,
        IReadOnlySet<string>? grantedPermissions,
        string? screenComment = null,
        IReadOnlyDictionary<string, string?>? screenFields = null,
        IReadOnlyCollection<string>? requiredFieldNames = null)
        => TicketWorkflowTransitionEngine.Apply(
            this,
            RequireWorkflow(),
            toStatusId,
            occurredAt,
            actorUserId,
            Guid.NewGuid(),
            eventType,
            grantedPermissions,
            resolutionNote,
            screenComment,
            screenFields,
            requiredFieldNames);

    public virtual void SetPlanningEstimate(decimal? storyPoints, int? originalEstimateMinutes)
    {
        EnsureNotTerminal();
        if (storyPoints.HasValue)
        {
            if (storyPoints.Value < 0m || storyPoints.Value > TicketingConsts.MaxStoryPoints)
            {
                throw new BusinessException(TicketingErrorCodes.InvalidStoryPoints);
            }

            storyPoints = decimal.Round(storyPoints.Value, 2, MidpointRounding.AwayFromZero);
        }

        if (originalEstimateMinutes.HasValue &&
            (originalEstimateMinutes.Value < 0 || originalEstimateMinutes.Value > TicketingConsts.MaxOriginalEstimateMinutes))
        {
            throw new BusinessException(TicketingErrorCodes.InvalidOriginalEstimate);
        }

        StoryPoints = storyPoints;
        OriginalEstimateMinutes = originalEstimateMinutes;
    }

    public virtual void AssignSprint(Guid sprintId)
    {
        EnsureNotTerminal();
        if (sprintId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.SprintProjectRequired);
        }

        SprintId = sprintId;
    }

    public virtual void ClearSprint()
    {
        SprintId = null;
    }

    protected virtual T ToEto<T>(Action<T>? configure = null) where T : TicketEto, new()
    {
        var eto = new T
        {
            Id = Guid.NewGuid(),
            TicketId = Id,
            TenantId = TenantId,
            TicketNumber = Number,
            ProjectId = ProjectId,
            CategoryId = CategoryId,
            Priority = Priority,
            WorkflowStatusId = WorkflowStatusId,
            OrganizationUnitId = OrganizationUnitId,
            AssigneeId = AssignedAgentId,
            RequesterUserId = RequesterUserId,
            OccurredAt = DateTime.UtcNow
        };

        configure?.Invoke(eto);
        return eto;
    }
}

internal sealed class DeferredInvoiceRefund
{
    public Guid EventId { get; set; }

    public Guid InvoiceId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public Guid? PaymentRequestId { get; set; }

    public string Currency { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTime OccurredAt { get; set; }
}
