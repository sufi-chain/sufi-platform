using System.Linq;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore.Repositories;

public class EfCoreTicketRepository :
    EfCoreRepository<ITicketingDbContext, Ticket, Guid>,
    ITicketRepository
{
    private readonly IRepository<TicketStatusHistory, Guid> _statusHistory;

    public EfCoreTicketRepository(
        IDbContextProvider<ITicketingDbContext> dbContextProvider,
        IRepository<TicketStatusHistory, Guid> statusHistory)
        : base(dbContextProvider)
    {
        _statusHistory = statusHistory;
    }

    public override async Task<Ticket> InsertAsync(Ticket entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        await PersistHistoryAsync(entity, cancellationToken);
        return await base.InsertAsync(entity, autoSave, cancellationToken);
    }

    public override async Task<Ticket> UpdateAsync(Ticket entity, bool autoSave = false, CancellationToken cancellationToken = default)
    {
        await PersistHistoryAsync(entity, cancellationToken);
        return await base.UpdateAsync(entity, autoSave, cancellationToken);
    }

    private async Task PersistHistoryAsync(Ticket entity, CancellationToken cancellationToken)
    {
        foreach (var history in entity.ConsumePendingStatusHistory())
        {
            await _statusHistory.InsertAsync(history, autoSave: false, cancellationToken: cancellationToken);
        }
    }

    private async Task<List<Guid>> GetOpenWorkflowStatusIdsAsync(CancellationToken cancellationToken)
    {
        var db = await GetDbContextAsync();
        return await db.Set<TicketWorkflowStatus>()
            .Where(status => !status.IsFinal && !status.IsCancelled)
            .Select(status => status.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<IQueryable<Ticket>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public virtual async Task<Ticket?> FindByNumberAsync(
        string number,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .IncludeDetails(includeDetails)
            .FirstOrDefaultAsync(x => x.Number == number, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Ticket?> FindByPrimaryChatSessionIdAsync(
        Guid chatSessionId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .IncludeDetails(includeDetails)
            .FirstOrDefaultAsync(x => x.PrimaryChatSessionId == chatSessionId, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Ticket?> FindByCommentIdAsync(
        Guid commentId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetDbSetAsync())
            .IncludeDetails(includeDetails)
            .FirstOrDefaultAsync(
                ticket => ticket.Comments.Any(comment => comment.Id == commentId),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Ticket?> FindByAttachmentFileIdAsync(
        Guid fileId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var commentId = await dbContext.TicketCommentAttachments
            .Where(attachment => attachment.Id == fileId)
            .Select(attachment => attachment.CommentId)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        if (commentId == Guid.Empty)
        {
            return null;
        }

        return await FindByCommentIdAsync(commentId, includeDetails, cancellationToken);
    }

    public virtual async Task<int> GetOpenCountByAgentAsync(Guid agentId, CancellationToken cancellationToken = default)
    {
        var openIds = await GetOpenWorkflowStatusIdsAsync(cancellationToken);
        return await (await GetQueryableAsync())
            .CountAsync(
                x => x.AssignedAgentId == agentId && openIds.Contains(x.WorkflowStatusId),
                GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetListByQueueAsync(
        Guid? organizationUnitId = null,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        Guid? assigneeId = null,
        int maxResultCount = 100,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default)
    {
        return await GetPagedListByQueueAsync(
            organizationUnitId,
            workflowStatusIds,
            priority,
            assigneeId,
            skipCount: 0,
            maxResultCount: maxResultCount,
            restrictToProjectIds: restrictToProjectIds,
            cancellationToken: cancellationToken);
    }

    public virtual async Task<long> GetCountByQueueAsync(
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
        CancellationToken cancellationToken = default)
    {
        var query = await BuildQueueQueryAsync(
            organizationUnitId,
            workflowStatusIds,
            priority,
            assigneeId,
            projectId,
            workQueueId,
            slaStatus,
            keyword,
            restrictToProjectIds,
            unassignedOnly,
            withoutSla,
            requireSlaDue,
            noProjectOnly,
            number,
            issueTypeId,
            parentTicketId,
            customFieldTicketIds,
            dueOnOrBefore,
            ticketIds,
            savedQuery,
            backlogOnly,
            sprintId);

        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetPagedListByQueueAsync(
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
        CancellationToken cancellationToken = default)
    {
        var query = await BuildQueueQueryAsync(
            organizationUnitId,
            workflowStatusIds,
            priority,
            assigneeId,
            projectId,
            workQueueId,
            slaStatus,
            keyword,
            restrictToProjectIds,
            unassignedOnly,
            withoutSla,
            requireSlaDue,
            noProjectOnly,
            number,
            issueTypeId,
            parentTicketId,
            customFieldTicketIds,
            dueOnOrBefore,
            ticketIds,
            savedQuery,
            backlogOnly,
            sprintId);

        if (customFieldOrder is { Count: > 0 })
        {
            var rank = customFieldOrder.Select((id, index) => (id, index)).ToDictionary(item => item.id, item => item.index);
            var matched = await query.ToListAsync(GetCancellationToken(cancellationToken));
            return matched
                .OrderBy(ticket => rank.TryGetValue(ticket.Id, out var index) ? index : int.MaxValue)
                .ThenByDescending(ticket => ticket.CreationTime)
                .Skip(skipCount)
                .Take(maxResultCount)
                .ToList();
        }

        query = await ApplyProviderSortingAsync(query, sorting);

        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual async Task<IQueryable<Ticket>> BuildQueueQueryAsync(
        Guid? organizationUnitId,
        IReadOnlyCollection<Guid>? workflowStatusIds,
        TicketPriority? priority,
        Guid? assigneeId,
        Guid? projectId,
        Guid? workQueueId,
        TicketSlaStatus? slaStatus,
        string? keyword,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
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
        Guid? sprintId = null)
    {
        var query = await GetQueryableAsync();

        if (organizationUnitId.HasValue)
        {
            query = query.Where(x => x.OrganizationUnitId == organizationUnitId.Value);
        }

        if (workflowStatusIds is { Count: > 0 })
        {
            query = query.Where(x => workflowStatusIds.Contains(x.WorkflowStatusId));
        }

        if (priority.HasValue)
        {
            query = query.Where(x => x.Priority == priority.Value);
        }

        if (!unassignedOnly && assigneeId.HasValue)
        {
            query = query.Where(x => x.AssignedAgentId == assigneeId.Value);
        }

        if (noProjectOnly)
        {
            query = query.Where(x => x.ProjectId == null);
        }
        else if (projectId.HasValue)
        {
            query = query.Where(x => x.ProjectId == projectId.Value);
        }

        if (workQueueId.HasValue)
        {
            query = query.Where(x => x.WorkQueueId == workQueueId.Value);
        }

        if (slaStatus.HasValue)
        {
            query = query.Where(x => x.SlaStatus == slaStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x =>
                x.Subject.Contains(keyword) ||
                x.Number.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(number))
        {
            query = query.Where(x => x.Number.Contains(number));
        }

        if (issueTypeId.HasValue)
        {
            query = query.Where(x => x.IssueTypeId == issueTypeId.Value);
        }

        if (parentTicketId.HasValue)
        {
            query = query.Where(x => x.ParentTicketId == parentTicketId.Value);
        }

        if (customFieldTicketIds != null)
        {
            query = query.Where(x => customFieldTicketIds.Contains(x.Id));
        }

        query = TicketBoardColumnFilter.Apply(query, ticketIds, dueOnOrBefore);
        if (savedQuery != null)
        {
            query = EfCoreTicketJqlTranslator.Where(query, savedQuery);
        }

        return TicketQueueFilter.Apply(query, unassignedOnly, withoutSla, requireSlaDue, backlogOnly, sprintId)
            .WhereAccessibleProjects(restrictToProjectIds);
    }

    public virtual async Task<List<TicketHierarchyRow>> ListHierarchyAsync(
        Guid projectId,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default)
    {
        var tickets = await (await GetQueryableAsync())
            .Where(ticket => ticket.ProjectId == projectId)
            .WhereAccessibleProjects(restrictToProjectIds)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return tickets.Select(ticket => new TicketHierarchyRow
        {
            Id = ticket.Id,
            ParentTicketId = ticket.ParentTicketId,
            IssueTypeId = ticket.IssueTypeId,
            Subject = ticket.Subject,
            Number = ticket.Number,
            Priority = ticket.Priority,
            AssigneeId = ticket.AssignedAgentId
        }).ToList();
    }

    public virtual async Task<List<Ticket>> ListMissingLabelNamesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await TicketLabelNameFilter
            .Missing(await GetQueryableAsync(), ids)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<Ticket>> ApplyProviderSortingAsync(IQueryable<Ticket> query, string? sorting)
    {
        if (sorting?.Contains("boardrank", StringComparison.OrdinalIgnoreCase) != true)
        {
            return ApplySorting(query, sorting);
        }

        var db = await GetDbContextAsync();
        var collation = db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true
            ? "C"
            : SqlServerBinaryCollation;
        return ApplySorting(query, sorting, collation);
    }

    private const string SqlServerBinaryCollation = "Latin1_General_BIN";

    protected virtual IQueryable<Ticket> ApplySorting(IQueryable<Ticket> query, string? sorting)
    {
        return ApplySorting(query, sorting, SqlServerBinaryCollation);
    }

    private static IQueryable<Ticket> ApplySorting(IQueryable<Ticket> query, string? sorting, string binaryCollation)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderByDescending(x => x.CreationTime).ThenByDescending(x => x.Id);
        }

        var part = sorting.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).First();
        var descending = part.EndsWith(" DESC", StringComparison.OrdinalIgnoreCase);
        var field = descending ? part[..^5].Trim() : part.Trim();

        var ordered = field.ToLowerInvariant() switch
        {
            "number" => descending ? query.OrderByDescending(x => x.Number) : query.OrderBy(x => x.Number),
            "subject" => descending ? query.OrderByDescending(x => x.Subject) : query.OrderBy(x => x.Subject),
            "status" => descending ? query.OrderByDescending(x => x.WorkflowStatusId) : query.OrderBy(x => x.WorkflowStatusId),
            "priority" => descending ? query.OrderByDescending(x => x.Priority) : query.OrderBy(x => x.Priority),
            "creationtime" => descending ? query.OrderByDescending(x => x.CreationTime) : query.OrderBy(x => x.CreationTime),
            "boardrank" => descending
                ? query.OrderBy(x => x.BoardRank == null || x.BoardRank == string.Empty)
                    .ThenByDescending(x => EF.Functions.Collate(x.BoardRank, binaryCollation))
                : query.OrderBy(x => x.BoardRank == null || x.BoardRank == string.Empty)
                    .ThenBy(x => EF.Functions.Collate(x.BoardRank, binaryCollation)),
            _ => query.OrderByDescending(x => x.CreationTime)
        };

        return ordered.ThenByDescending(x => x.Id);
    }

   public virtual async Task<long> GetCountByWorkflowStatusAsync(
       Guid workflowStatusId,
       IReadOnlyCollection<Guid>? restrictToProjectIds = null,
       CancellationToken cancellationToken = default)
   {
       var query = (await GetQueryableAsync()).Where(x => x.WorkflowStatusId == workflowStatusId);
       return await query.WhereAccessibleProjects(restrictToProjectIds)
           .LongCountAsync(GetCancellationToken(cancellationToken));
   }

    public virtual async Task<long> GetCountByRequesterAsync(
        Guid requesterUserId,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        string? keyword = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildRequesterQueryAsync(requesterUserId, workflowStatusIds, keyword);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetPagedListByRequesterAsync(
        Guid requesterUserId,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        string? keyword = null,
        string? sorting = null,
        int skipCount = 0,
        int maxResultCount = 10,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildRequesterQueryAsync(requesterUserId, workflowStatusIds, keyword);
        query = await ApplyProviderSortingAsync(query, sorting);

        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual async Task<IQueryable<Ticket>> BuildRequesterQueryAsync(
        Guid requesterUserId,
        IReadOnlyCollection<Guid>? workflowStatusIds,
        string? keyword)
    {
        var query = (await GetQueryableAsync())
            .Where(x => x.RequesterUserId == requesterUserId);

        if (workflowStatusIds is { Count: > 0 })
        {
            query = query.Where(x => workflowStatusIds.Contains(x.WorkflowStatusId));
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x => x.Subject.Contains(keyword) || x.Number.Contains(keyword));
        }

        return query;
    }

   public virtual async Task<List<Ticket>> GetSlaActiveTicketsAsync(
        int maxResultCount = 200,
        CancellationToken cancellationToken = default)
    {
        var openIds = await GetOpenWorkflowStatusIdsAsync(cancellationToken);
        return await (await GetQueryableAsync())
            .Where(x =>
                openIds.Contains(x.WorkflowStatusId) &&
                (x.ResponseDueAt != null || x.ResolutionDueAt != null))
           .OrderBy(x => x.ResponseDueAt ?? x.ResolutionDueAt)
           .Take(maxResultCount)
           .ToListAsync(GetCancellationToken(cancellationToken));
   }

    public virtual async Task<List<Ticket>> GetOpenTicketsForAutomationAsync(
        Guid? projectId,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var openIds = await GetOpenWorkflowStatusIdsAsync(cancellationToken);
        var query = (await GetQueryableAsync()).Where(ticket => openIds.Contains(ticket.WorkflowStatusId));
        if (projectId != null)
        {
            query = query.Where(ticket => ticket.ProjectId == projectId);
        }

        return await query
            .OrderBy(ticket => ticket.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetTeamQueueCountAsync(
        IReadOnlyList<Guid> organizationUnitIds,
        bool unassignedOnly = false,
        IReadOnlyCollection<Guid>? workflowStatusIds = null,
        TicketPriority? priority = null,
        TicketSlaStatus? slaStatus = null,
        string? keyword = null,
        IReadOnlyCollection<Guid>? restrictToProjectIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildTeamQueueQueryAsync(
            organizationUnitIds, unassignedOnly, workflowStatusIds, priority, slaStatus, keyword, restrictToProjectIds);

        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetTeamQueuePagedListAsync(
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
        CancellationToken cancellationToken = default)
    {
        var query = await BuildTeamQueueQueryAsync(
            organizationUnitIds, unassignedOnly, workflowStatusIds, priority, slaStatus, keyword, restrictToProjectIds);

        query = await ApplyProviderSortingAsync(query, sorting);

        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual async Task<IQueryable<Ticket>> BuildTeamQueueQueryAsync(
        IReadOnlyList<Guid> organizationUnitIds,
        bool unassignedOnly,
        IReadOnlyCollection<Guid>? workflowStatusIds,
        TicketPriority? priority,
        TicketSlaStatus? slaStatus,
        string? keyword,
        IReadOnlyCollection<Guid>? restrictToProjectIds)
    {
        var query = await GetQueryableAsync();

        // No team OUs ⇒ never match (avoids returning the whole table).
        if (organizationUnitIds is not { Count: > 0 })
        {
            return query.Where(x => false);
        }

        query = query.Where(x => x.OrganizationUnitId != null && organizationUnitIds.Contains(x.OrganizationUnitId.Value));

        if (unassignedOnly)
        {
            query = query.Where(x => x.AssignedAgentId == null);
        }

        if (workflowStatusIds is { Count: > 0 })
        {
            query = query.Where(x => workflowStatusIds.Contains(x.WorkflowStatusId));
        }

        if (priority.HasValue)
        {
            query = query.Where(x => x.Priority == priority.Value);
        }

        if (slaStatus.HasValue)
        {
            query = query.Where(x => x.SlaStatus == slaStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x => x.Subject.Contains(keyword) || x.Number.Contains(keyword));
        }

        return query.WhereAccessibleProjects(restrictToProjectIds);
    }

    public virtual async Task<long> CountByJqlAsync(
        TicketJqlNode? filter,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default)
    {
        var query = EfCoreTicketJqlTranslator.Where(await GetQueryableAsync(), filter)
            .WhereAccessibleProjects(restrictToProjectIds);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> SearchByJqlAsync(
        TicketJqlNode? filter,
        IReadOnlyList<TicketJqlSort> order,
        int skipCount,
        int maxResultCount,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default)
    {
        var query = TicketJqlOrdering.Apply(
                EfCoreTicketJqlTranslator.Where(await GetQueryableAsync(), filter),
                order)
            .WhereAccessibleProjects(restrictToProjectIds);
        return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetUnassignedWorkflowStatusAsync(
        Guid? tenantId,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(ticket => ticket.WorkflowStatusId == Guid.Empty && ticket.TenantId == tenantId)
            .OrderBy(ticket => ticket.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> AssignWorkflowStatusIfEmptyAsync(
        Guid ticketId,
        Guid workflowStatusId,
        CancellationToken cancellationToken = default)
    {
        if (workflowStatusId == Guid.Empty)
        {
            return false;
        }

        var updated = await (await GetDbSetAsync())
            .Where(ticket => ticket.Id == ticketId && ticket.WorkflowStatusId == Guid.Empty && !ticket.IsDeleted)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(ticket => ticket.WorkflowStatusId, workflowStatusId),
                GetCancellationToken(cancellationToken));
        return updated > 0;
    }

    public virtual async Task<List<Ticket>> GetByWorkflowStatusAsync(
        Guid? tenantId,
        Guid workflowStatusId,
        IReadOnlyCollection<Guid> projectIds,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        if (projectIds.Count == 0)
        {
            return [];
        }

        return await (await GetQueryableAsync())
            .Where(ticket =>
                ticket.TenantId == tenantId
                && ticket.WorkflowStatusId == workflowStatusId
                && ticket.ProjectId != null
                && projectIds.Contains(ticket.ProjectId.Value))
            .OrderBy(ticket => ticket.CreationTime)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> ReplaceWorkflowStatusAsync(
        Guid ticketId,
        Guid fromStatusId,
        Guid toStatusId,
        CancellationToken cancellationToken = default)
    {
        if (fromStatusId == Guid.Empty || toStatusId == Guid.Empty || fromStatusId == toStatusId)
        {
            return false;
        }

        var updated = await (await GetDbSetAsync())
            .Where(ticket => ticket.Id == ticketId && ticket.WorkflowStatusId == fromStatusId && !ticket.IsDeleted)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(ticket => ticket.WorkflowStatusId, toStatusId),
                GetCancellationToken(cancellationToken));
        return updated > 0;
    }

    public virtual async Task<long> CountInColumnAsync(
        Guid? projectId,
        Guid workflowStatusId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .InColumn(projectId, workflowStatusId)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual Task<string?> FindFirstBoardRankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default) =>
        RankAsync(projectId, workflowStatusId, excludeTicketId, descending: false, beforeRank: null, cancellationToken);

    public virtual Task<string?> FindLastBoardRankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default) =>
        RankAsync(projectId, workflowStatusId, excludeTicketId, descending: true, beforeRank: null, cancellationToken);

    public virtual Task<string?> FindBoardRankBeforeAsync(
        Guid? projectId,
        Guid workflowStatusId,
        string rank,
        Guid? excludeTicketId,
        CancellationToken cancellationToken = default) =>
        RankAsync(projectId, workflowStatusId, excludeTicketId, descending: true, beforeRank: rank, cancellationToken);

    private async Task<string?> RankAsync(
        Guid? projectId,
        Guid workflowStatusId,
        Guid? excludeTicketId,
        bool descending,
        string? beforeRank,
        CancellationToken cancellationToken)
    {
        var ranks = await (await GetQueryableAsync())
            .RankedInColumn(projectId, workflowStatusId, excludeTicketId)
            .Select(ticket => ticket.BoardRank!)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return BoardRank.Pick(ranks, descending, beforeRank);
    }
}
