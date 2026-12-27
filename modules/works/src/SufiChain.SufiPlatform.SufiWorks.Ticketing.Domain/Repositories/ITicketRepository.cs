using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public interface ITicketRepository : IRepository<Ticket, Guid>
{
    Task<Ticket?> FindByNumberAsync(string number, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<Ticket?> FindByPrimaryChatSessionIdAsync(Guid chatSessionId, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<Ticket?> FindByCommentIdAsync(Guid commentId, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<Ticket?> FindByAttachmentFileIdAsync(Guid fileId, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<int> GetOpenCountByAgentAsync(Guid agentId, CancellationToken cancellationToken = default);

    Task<List<Ticket>> GetListByQueueAsync(
        Guid? organizationUnitId = null,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        Guid? assigneeId = null,
        int maxResultCount = 100,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default);

    Task<long> GetCountByQueueAsync(
        Guid? organizationUnitId = null,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        Guid? assigneeId = null,
        Guid? projectId = null,
        Guid? workQueueId = null,
        TicketSlaStatus? slaStatus = null,
        string? keyword = null,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        bool unassignedOnly = false,
        bool withoutSla = false,
        bool requireSlaDue = false,
        bool noProjectOnly = false,
        string? number = null,
        Guid? issueTypeId = null,
        Guid? parentTicketId = null,
        IReadOnlyCollection<Guid>? customFieldTicketIds = null,
        DateTime? dueOnOrBefore = null,
        IReadOnlyCollection<Guid>? ticketIds = null,
        TicketJqlNode? savedQuery = null,
        bool backlogOnly = false,
        Guid? sprintId = null,
        CancellationToken cancellationToken = default);

   Task<List<Ticket>> GetPagedListByQueueAsync(
       Guid? organizationUnitId = null,
       IReadOnlyCollection<Guid>? workflowStatusIds = null,
       TicketPriority? priority = null,
       Guid? assigneeId = null,
       Guid? projectId = null,
       Guid? workQueueId = null,
       TicketSlaStatus? slaStatus = null,
       string? keyword = null,
       string? sorting = null,
       int skipCount = 0,
       int maxResultCount = 10,
       IReadOnlyCollection<Guid>? restrictToProjectIds = null,
       bool unassignedOnly = false,
       bool withoutSla = false,
       bool requireSlaDue = false,
       bool noProjectOnly = false,
       string? number = null,
       Guid? issueTypeId = null,
       Guid? parentTicketId = null,
       IReadOnlyCollection<Guid>? customFieldTicketIds = null,
       IReadOnlyList<Guid>? customFieldOrder = null,
       DateTime? dueOnOrBefore = null,
       IReadOnlyCollection<Guid>? ticketIds = null,
       TicketJqlNode? savedQuery = null,
       bool backlogOnly = false,
       Guid? sprintId = null,
       CancellationToken cancellationToken = default);

    Task<List<TicketHierarchyRow>> ListHierarchyAsync(
        Guid projectId,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tickets in <paramref name="ids"/> whose <see cref="Ticket.LabelNames"/> is still null.
    /// </summary>
    Task<List<Ticket>> ListMissingLabelNamesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Team queue: tickets routed to any of the agent's organization units. When
    /// <paramref name="unassignedOnly"/> is true, only tickets still awaiting claim
    /// (<c>AssignedAgentId</c> is null) are returned. Used by the Agent Workspace.
    /// </summary>
    Task<long> GetTeamQueueCountAsync(
        IReadOnlyList<Guid> organizationUnitIds,
        bool unassignedOnly = false,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        TicketSlaStatus? slaStatus = null,
        string? keyword = null,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Paged team queue list — see <see cref="GetTeamQueueCountAsync"/>.
    /// </summary>
    Task<List<Ticket>> GetTeamQueuePagedListAsync(
        IReadOnlyList<Guid> organizationUnitIds,
        bool unassignedOnly = false,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        TicketSlaStatus? slaStatus = null,
        string? keyword = null,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = 10,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default);

   Task<long> GetCountByWorkflowStatusAsync(
       Guid workflowStatusId,
       IReadOnlyCollection<Guid>? restrictToProjectIds = null,
       CancellationToken cancellationToken = default);

    Task<long> GetCountByRequesterAsync(
        Guid requesterUserId,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        string? keyword = null,
        CancellationToken cancellationToken = default);

    Task<List<Ticket>> GetPagedListByRequesterAsync(
        Guid requesterUserId,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        string? keyword = null,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = 10,
        CancellationToken cancellationToken = default);

   /// <summary>
   /// Active (non-terminal) tickets with SLA due dates for the scanner worker.
   /// </summary>
   Task<List<Ticket>> GetSlaActiveTicketsAsync(int maxResultCount = 200, CancellationToken cancellationToken = default);

    /// <summary>Open tickets a scheduled automation rule may visit. Project null means every project in the tenant.</summary>
    Task<List<Ticket>> GetOpenTicketsForAutomationAsync(Guid? projectId, int maxResultCount, CancellationToken cancellationToken = default);

    Task<long> CountByJqlAsync(
        TicketJqlNode? filter,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default);

    Task<List<Ticket>> SearchByJqlAsync(
        TicketJqlNode? filter,
        IReadOnlyList<TicketJqlSort> order,
        int skipCount,
        int maxResultCount,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default);

   /// <summary>
   /// Tickets whose workflow status was never assigned (the empty guid left by the 13.0a column add).
   /// </summary>
   Task<List<Ticket>> GetUnassignedWorkflowStatusAsync(
       Guid? tenantId,
       int maxResultCount,
       CancellationToken cancellationToken = default);

   /// <summary>
   /// Sets <see cref="Ticket.WorkflowStatusId"/> only when it is still empty. Does not write history or timeline rows.
   /// </summary>
   Task<bool> AssignWorkflowStatusIfEmptyAsync(
       Guid ticketId,
       Guid workflowStatusId,
       CancellationToken cancellationToken = default);

    /// <summary>
    /// Tickets still pointing at one workflow status. Used to move cancelled rows onto the project workflow.
    /// </summary>
    Task<List<Ticket>> GetByWorkflowStatusAsync(
        Guid? tenantId,
        Guid workflowStatusId,
        IReadOnlyCollection<Guid> projectIds,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the status id only when it still equals <paramref name="fromStatusId"/>. A second pass changes nothing.
    /// </summary>
    Task<bool> ReplaceWorkflowStatusAsync(
        Guid ticketId,
        Guid fromStatusId,
        Guid toStatusId,
        CancellationToken cancellationToken = default);

    Task<long> CountInColumnAsync(
        Guid? projectId,
        Guid workflowStatusId,
        CancellationToken cancellationToken = default);

    Task<string?> FindFirstBoardRankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default);

    Task<string?> FindLastBoardRankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default);

    Task<string?> FindBoardRankBeforeAsync(
        Guid? projectId,
        Guid workflowStatusId,
        string rank,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default);
}
