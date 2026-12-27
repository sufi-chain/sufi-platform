using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Repositories.MongoDB;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;

public class MongoTicketRepository :
    MongoDbRepository<ITicketingMongoDbContext, Ticket, Guid>,
    ITicketRepository
{
    private readonly IRepository<TicketWorkflow, Guid> _workflows;
    private readonly IRepository<TicketStatusHistory, Guid> _statusHistory;

    public MongoTicketRepository(
        IMongoDbContextProvider<ITicketingMongoDbContext> dbContextProvider,
        IRepository<TicketWorkflow, Guid> workflows,
        IRepository<TicketStatusHistory, Guid> statusHistory)
        : base(dbContextProvider)
    {
        _workflows = workflows;
        _statusHistory = statusHistory;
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
        var workflows = await _workflows.GetListAsync(cancellationToken: GetCancellationToken(cancellationToken));
        return workflows
            .SelectMany(workflow => workflow.Statuses)
            .Where(status => !status.IsFinal && !status.IsCancelled)
            .Select(status => status.Id)
            .ToList();
    }

    public override async Task<Ticket> GetAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var ticket = await base.GetAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return includeDetails
            ? await IncludeDetailsAsync(ticket, GetCancellationToken(cancellationToken))
            : ticket;
    }

    public override async Task<Ticket?> FindAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var ticket = await base.FindAsync(id, includeDetails, GetCancellationToken(cancellationToken));
        return ticket != null && includeDetails
            ? await IncludeDetailsAsync(ticket, GetCancellationToken(cancellationToken))
            : ticket;
    }

    public override async Task<Ticket> InsertAsync(
        Ticket entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        await PersistHistoryAsync(entity, cancellationToken);
        var comments = entity.Comments.ToList();
        var events = entity.Events.ToList();
        entity.Comments.Clear();
        entity.Events.Clear();

        var ticket = await base.InsertAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        await PersistChildrenAsync(ticket, comments, events, GetCancellationToken(cancellationToken));

        return ticket;
    }

    public override Task<Ticket> UpdateAsync(
        Ticket entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default)
    {
        return UpdateWithChildrenAsync(entity, autoSave, cancellationToken);
    }

    public virtual async Task<Ticket?> FindByNumberAsync(
        string number,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var ticket = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.Number == number, GetCancellationToken(cancellationToken));

        return ticket != null && includeDetails
            ? await IncludeDetailsAsync(ticket, GetCancellationToken(cancellationToken))
            : ticket;
    }

    public virtual async Task<Ticket?> FindByPrimaryChatSessionIdAsync(
        Guid chatSessionId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var ticket = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .FirstOrDefaultAsync(x => x.PrimaryChatSessionId == chatSessionId, GetCancellationToken(cancellationToken));

        return ticket != null && includeDetails
            ? await IncludeDetailsAsync(ticket, GetCancellationToken(cancellationToken))
            : ticket;
    }

    public virtual async Task<Ticket?> FindByCommentIdAsync(
        Guid commentId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var comment = await dbContext.Comments
            .Find(x => x.Id == commentId && !x.IsDeleted)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        if (comment == null)
        {
            return null;
        }

        return await FindAsync(comment.TicketId, includeDetails, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<Ticket?> FindByAttachmentFileIdAsync(
        Guid fileId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var attachment = await dbContext.CommentAttachments
            .Find(x => x.Id == fileId)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
        if (attachment == null)
        {
            return null;
        }

        return await FindByCommentIdAsync(attachment.CommentId, includeDetails, cancellationToken);
    }

    public virtual async Task<int> GetOpenCountByAgentAsync(Guid agentId, CancellationToken cancellationToken = default)
    {
        var openIds = await GetOpenWorkflowStatusIdsAsync(cancellationToken);
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
            restrictToProjectIds: restrictToProjectIds,
            maxResultCount: maxResultCount,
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

        query = ApplySorting(query, sorting);

        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

   public virtual async Task<long> GetCountByWorkflowStatusAsync(
       Guid workflowStatusId,
       IReadOnlyCollection<Guid>? restrictToProjectIds = null,
       CancellationToken cancellationToken = default)
   {
       var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
           .Where(x => x.WorkflowStatusId == workflowStatusId);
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
        query = ApplySorting(query, sorting);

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
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
        var query = (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .Where(ticket => openIds.Contains(ticket.WorkflowStatusId));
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

        query = ApplySorting(query, sorting);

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

        // No team OUs ⇒ never match (avoids returning the whole collection).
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
            query = MongoTicketJqlTranslator.Where(query, savedQuery);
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

    protected virtual IQueryable<Ticket> ApplySorting(IQueryable<Ticket> query, string? sorting)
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
                ? query.OrderBy(x => x.BoardRank == null || x.BoardRank == string.Empty).ThenByDescending(x => x.BoardRank)
                : query.OrderBy(x => x.BoardRank == null || x.BoardRank == string.Empty).ThenBy(x => x.BoardRank),
            _ => query.OrderByDescending(x => x.CreationTime)
        };

        return ordered.ThenByDescending(x => x.Id);
    }

    protected virtual async Task<Ticket> UpdateWithChildrenAsync(
        Ticket entity,
        bool autoSave,
        CancellationToken cancellationToken)
    {
        await PersistHistoryAsync(entity, cancellationToken);
        var comments = entity.Comments.ToList();
        var events = entity.Events.ToList();
        entity.Comments.Clear();
        entity.Events.Clear();

        var ticket = await base.UpdateAsync(entity, autoSave, GetCancellationToken(cancellationToken));

        var dbContext = await GetDbContextAsync(GetCancellationToken(cancellationToken));

        var commentIds = await dbContext.Comments
            .AsQueryable()
            .Where(x => x.TicketId == entity.Id)
            .Select(x => x.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (commentIds.Count > 0)
        {
            await dbContext.CommentAttachments.DeleteManyAsync(
                x => commentIds.Contains(x.CommentId),
                GetCancellationToken(cancellationToken));
        }

        await dbContext.Comments.DeleteManyAsync(
            x => x.TicketId == entity.Id,
            GetCancellationToken(cancellationToken));

        await dbContext.Events.DeleteManyAsync(
            x => x.TicketId == entity.Id,
            GetCancellationToken(cancellationToken));

        await PersistChildrenAsync(ticket, comments, events, GetCancellationToken(cancellationToken));

        return ticket;
    }

    protected virtual async Task PersistChildrenAsync(
        Ticket ticket,
        List<TicketComment> comments,
        List<TicketEvent> events,
        CancellationToken cancellationToken)
    {
        if (comments.Count == 0 && events.Count == 0)
        {
            return;
        }

        var dbContext = await GetDbContextAsync(cancellationToken);
        var attachments = new List<TicketCommentAttachment>();

        foreach (var comment in comments)
        {
            attachments.AddRange(comment.Attachments);
            comment.Attachments.Clear();
        }

        if (comments.Count > 0)
        {
            await dbContext.Comments.InsertManyAsync(comments, cancellationToken: cancellationToken);
        }

        if (attachments.Count > 0)
        {
            await dbContext.CommentAttachments.InsertManyAsync(attachments, cancellationToken: cancellationToken);
        }

        if (events.Count > 0)
        {
            await dbContext.Events.InsertManyAsync(events, cancellationToken: cancellationToken);
        }

        ticket.Comments.Clear();
        ticket.Events.Clear();

        foreach (var comment in comments)
        {
            foreach (var attachment in attachments.Where(x => x.CommentId == comment.Id))
            {
                comment.Attachments.Add(attachment);
            }

            ticket.Comments.Add(comment);
        }

        foreach (var evt in events)
        {
            ticket.Events.Add(evt);
        }
    }

    protected virtual async Task<Ticket> IncludeDetailsAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        var dbContext = await GetDbContextAsync(cancellationToken);

        var comments = await dbContext.Comments
            .AsQueryable()
            .Where(x => x.TicketId == ticket.Id)
            .OrderBy(x => x.CreationTime)
            .ToListAsync(cancellationToken);

        var commentIds = comments.Select(x => x.Id).ToList();
        var attachments = commentIds.Count > 0
            ? await dbContext.CommentAttachments
                .AsQueryable()
                .Where(x => commentIds.Contains(x.CommentId))
                .ToListAsync(cancellationToken)
            : [];

        var events = await dbContext.Events
            .AsQueryable()
            .Where(x => x.TicketId == ticket.Id)
            .OrderBy(x => x.OccurredAt)
            .ToListAsync(cancellationToken);

        ticket.Comments.Clear();
        ticket.Events.Clear();

        foreach (var comment in comments)
        {
            comment.Attachments.Clear();
            foreach (var attachment in attachments.Where(x => x.CommentId == comment.Id))
            {
                comment.Attachments.Add(attachment);
            }

            ticket.Comments.Add(comment);
        }

        foreach (var evt in events)
        {
            ticket.Events.Add(evt);
        }

        return ticket;
    }

    public virtual async Task<long> CountByJqlAsync(
        TicketJqlNode? filter,
        IReadOnlyCollection<Guid>? restrictToProjectIds,
        CancellationToken cancellationToken = default)
    {
        var query = MongoTicketJqlTranslator.Where(await GetQueryableAsync(), filter)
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
                MongoTicketJqlTranslator.Where(await GetQueryableAsync(), filter),
                order)
            .WhereAccessibleProjects(restrictToProjectIds);
        return await query.Skip(skipCount).Take(maxResultCount).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Ticket>> GetUnassignedWorkflowStatusAsync(
        Guid? tenantId,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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

        var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
        var result = await collection.UpdateOneAsync(
            ticket => ticket.Id == ticketId && ticket.WorkflowStatusId == Guid.Empty && !ticket.IsDeleted,
            Builders<Ticket>.Update.Set(ticket => ticket.WorkflowStatusId, workflowStatusId),
            cancellationToken: GetCancellationToken(cancellationToken));
        return result.ModifiedCount > 0;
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

        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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

        var collection = await GetCollectionAsync(GetCancellationToken(cancellationToken));
        var result = await collection.UpdateOneAsync(
            ticket => ticket.Id == ticketId && ticket.WorkflowStatusId == fromStatusId && !ticket.IsDeleted,
            Builders<Ticket>.Update.Set(ticket => ticket.WorkflowStatusId, toStatusId),
            cancellationToken: GetCancellationToken(cancellationToken));
        return result.ModifiedCount > 0;
    }

    public virtual async Task<long> CountInColumnAsync(
        Guid? projectId,
        Guid workflowStatusId,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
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
        var ranks = await (await GetQueryableAsync(GetCancellationToken(cancellationToken)))
            .RankedInColumn(projectId, workflowStatusId, excludeTicketId)
            .Select(ticket => ticket.BoardRank!)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return BoardRank.Pick(ranks, descending, beforeRank);
    }
}
