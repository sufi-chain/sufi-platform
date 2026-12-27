using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Files;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using System.Globalization;
using Volo.Abp.Authorization.Permissions;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using SufiChain.SufiPlatform.Identity;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketAppService : SufiApplicationService, ITicketAppService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly TicketManager _ticketManager;
    private readonly ITicketAutomationOrchestrator _orchestrator;
    private readonly IPresenceService _presenceService;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly TicketIntakeAttacher _intakeAttacher;

    public TicketAppService(
        ITicketRepository ticketRepository,
        TicketManager ticketManager,
        ITicketAutomationOrchestrator orchestrator,
        IPresenceService presenceService,
        IUnitOfWorkManager unitOfWorkManager,
        IIdentityUserRepository userRepository,
        TicketIntakeAttacher intakeAttacher)
    {
        _intakeAttacher = intakeAttacher;
        _ticketRepository = ticketRepository;
        _ticketManager = ticketManager;
        _orchestrator = orchestrator;
        _presenceService = presenceService;
        _unitOfWorkManager = unitOfWorkManager;
        _userRepository = userRepository;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> GetAsync(Guid id)
    {
        var ticket = await GetAccessibleTicketAsync(id);

        // Heal MaxValue dues from calendars that had no working hours (UI showed ~9378 in fa-IR).
        if (!ticket.IsTerminal && HasSentinelSlaDue(ticket))
        {
            await _orchestrator.RefreshSlaDueDatesAsync(ToContext(ticket));
            ticket = await GetAccessibleTicketAsync(id);
        }

        var dto = await FillIssueAsync(MapToDto(ticket), ticket);
        dto.ProjectName = await FindProjectNameAsync(ticket.ProjectId);
        dto.OrganizationUnitName = await FindOrganizationUnitNameAsync(ticket.OrganizationUnitId);
        return await StampAttachmentTokensAsync(dto);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<PagedResultDto<TicketListDto>> GetListAsync(GetTicketsInput input)
    {
        var sorting = string.IsNullOrWhiteSpace(input.Sorting) ? "CreationTime DESC" : input.Sorting;
        var customFieldTicketIds = await CustomFieldTicketIdsAsync(input);
        if (customFieldTicketIds is { Count: 0 } || input.TicketIds is { Length: 0 })
        {
            return new PagedResultDto<TicketListDto>(0, []);
        }

        var customFieldOrder = string.IsNullOrWhiteSpace(input.CustomFieldSortKey)
            ? null
            : await LazyServiceProvider.LazyGetRequiredService<ITicketCustomFieldIndexRepository>().ListTicketIdsOrderedAsync(
                input.CustomFieldSortKey,
                input.CustomFieldSortKind,
                input.CustomFieldSortDescending);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (input.ProjectId.HasValue)
        {
            scope.Ensure(input.ProjectId);
        }

        var restrict = scope.RestrictToProjectIds;
        var totalCount = await _ticketRepository.GetCountByQueueAsync(
            input.OrganizationUnitId,
            input.WorkflowStatusIds,
            input.Priority,
            input.UnassignedOnly ? null : input.AssigneeId,
            input.ProjectId,
            input.WorkQueueId,
            input.SlaStatus,
            input.Keyword,
            restrict,
            input.UnassignedOnly,
            input.WithoutSla,
            input.RequireSlaDue,
            input.NoProjectOnly,
            input.Number,
            input.IssueTypeId,
            input.ParentTicketId,
            customFieldTicketIds,
            dueOnOrBefore: input.DueOnOrBefore,
            ticketIds: input.TicketIds,
            savedQuery: null,
            backlogOnly: input.BacklogOnly,
            sprintId: input.SprintId);

        var tickets = await _ticketRepository.GetPagedListByQueueAsync(
            input.OrganizationUnitId,
            input.WorkflowStatusIds,
            input.Priority,
            input.UnassignedOnly ? null : input.AssigneeId,
            input.ProjectId,
            input.WorkQueueId,
            input.SlaStatus,
            input.Keyword,
            sorting,
            input.SkipCount,
            input.MaxResultCount,
            restrict,
            input.UnassignedOnly,
            input.WithoutSla,
            input.RequireSlaDue,
            input.NoProjectOnly,
            input.Number,
            input.IssueTypeId,
            input.ParentTicketId,
            customFieldTicketIds,
            customFieldOrder,
            dueOnOrBefore: input.DueOnOrBefore,
            ticketIds: input.TicketIds,
            savedQuery: null,
            backlogOnly: input.BacklogOnly,
            sprintId: input.SprintId);

        var names = await AssigneeNamesAsync(tickets);
        var projectNames = await ProjectNamesAsync(tickets);
        var statuses = await LoadStatusesAsync(tickets);
        var issueTypeNames = await IssueTypeNamesAsync(tickets);
        return new PagedResultDto<TicketListDto>(totalCount, tickets.Select(ticket =>
        {
            var dto = MapToListDto(ticket, statuses);
            if (ticket.AssignedAgentId is Guid agentId && names.TryGetValue(agentId, out var name))
            {
                dto.AssignedAgentName = name;
            }

            if (ticket.IssueTypeId is Guid issueTypeId && issueTypeNames.TryGetValue(issueTypeId, out var issueType))
            {
                dto.IssueTypeName = issueType.Name;
                dto.IssueTypeColor = issueType.Color;
            }

            ApplyProject(dto, ticket, projectNames);
            return dto;
        }).ToList());
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketProjectFilterOptionsDto> GetProjectFilterOptionsAsync()
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var projects = LazyServiceProvider.LazyGetRequiredService<IHelpDeskProjectRepository>();
        List<HelpDeskProject> list;
        if (scope.RestrictToProjectIds is null)
        {
            list = await projects.GetListAsync();
        }
        else if (scope.RestrictToProjectIds.Count == 0)
        {
            list = [];
        }
        else
        {
            var ids = scope.RestrictToProjectIds.ToList();
            list = await projects.GetListAsync(project => ids.Contains(project.Id));
        }

        if (!scope.IsUnrestricted)
        {
            list = list.Where(project => scope.Allows(project.Id)).ToList();
        }

        return new TicketProjectFilterOptionsDto
        {
            AllowNoProject = scope.IsUnrestricted,
            Projects = list
                .OrderBy(project => project.Name, StringComparer.Ordinal)
                .Select(project => new TicketProjectFilterOptionDto { Id = project.Id, Name = project.Name })
                .ToList()
        };
    }

    /// <summary>One project query for the page, not one query per row.</summary>
    protected virtual async Task<Dictionary<Guid, string>> ProjectNamesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets
            .Select(ticket => ticket.ProjectId)
            .Where(id => id.HasValue && id.Value != Guid.Empty)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0 || LazyServiceProvider == null)
        {
            return [];
        }

        var projects = LazyServiceProvider.LazyGetRequiredService<IHelpDeskProjectRepository>();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var found = await projects.GetListAsync(project => ids.Contains(project.Id));
        return found
            .Where(project => scope.Allows(project.Id))
            .ToDictionary(project => project.Id, project => project.Name);
    }

    protected static void ApplyProject(TicketListDto dto, Ticket ticket, IReadOnlyDictionary<Guid, string> names)
    {
        dto.ProjectId = ticket.ProjectId;
        if (ticket.ProjectId is not Guid projectId || projectId == Guid.Empty)
        {
            return;
        }

        if (names.TryGetValue(projectId, out var name) && !string.IsNullOrWhiteSpace(name))
        {
            dto.ProjectName = name;
            return;
        }

        dto.ProjectMissing = true;
    }

    protected virtual async Task ApplyPersonNamesAsync(TicketDto dto)
    {
        var ids = new List<Guid>();
        if (dto.AssignedAgentId is Guid agentId && agentId != Guid.Empty)
        {
            ids.Add(agentId);
        }

        if (dto.RequesterUserId is Guid requesterId && requesterId != Guid.Empty && !ids.Contains(requesterId))
        {
            ids.Add(requesterId);
        }

        if (ids.Count == 0)
        {
            return;
        }

        var users = await _userRepository.GetListByIdsAsync(ids);
        var names = users.ToDictionary(user => user.Id, DisplayName);
        if (dto.AssignedAgentId is Guid assigned && names.TryGetValue(assigned, out var agentName))
        {
            dto.AssignedAgentName = agentName;
        }

        if (dto.RequesterUserId is Guid requester && names.TryGetValue(requester, out var requesterName))
        {
            dto.RequesterName = requesterName;
        }
    }

    protected virtual async Task<Dictionary<Guid, string>> AssigneeNamesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets
            .Select(ticket => ticket.AssignedAgentId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await _userRepository.GetListByIdsAsync(ids);
        return users.ToDictionary(user => user.Id, DisplayName);
    }

    protected static string DisplayName(IdentityUser user)
    {
        var name = $"{user.Name} {user.Surname}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<PagedResultDto<TicketListDto>> GetTeamQueueAsync(GetTeamQueueInput input)
    {
        var agentId = CurrentUser.GetId();
        var ous = await _userRepository.GetOrganizationUnitsAsync(agentId);
        var ouIds = ous.Select(o => o.Id).ToList();

        var sorting = string.IsNullOrWhiteSpace(input.Sorting) ? "CreationTime DESC" : input.Sorting;
        var restrict = (await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider)).RestrictToProjectIds;

        var totalCount = await _ticketRepository.GetTeamQueueCountAsync(
            ouIds,
            input.UnassignedOnly,
            input.WorkflowStatusIds,
            input.Priority,
            input.SlaStatus,
            input.Keyword,
            restrict);

        var tickets = await _ticketRepository.GetTeamQueuePagedListAsync(
            ouIds,
            input.UnassignedOnly,
            input.WorkflowStatusIds,
            input.Priority,
            input.SlaStatus,
            input.Keyword,
            sorting,
            input.SkipCount,
            input.MaxResultCount,
            restrict);

        var statuses = await LoadStatusesAsync(tickets);
        return new PagedResultDto<TicketListDto>(totalCount, tickets.Select(ticket => MapToListDto(ticket, statuses)).ToList());
    }

    [Authorize(TicketingPermissions.Tickets.Create)]
    public virtual async Task<TicketDto> CreateAsync(CreateTicketInput input)
    {
        var assigneeId = input.AssignedAgentId is Guid assignee && assignee != Guid.Empty ? assignee : (Guid?)null;
        if (assigneeId.HasValue)
        {
            await EnsureCanAssignAsync();
        }

        await TicketProjectSelection.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var workflowId = await ResolveIssueWorkflowAsync(input.ProjectId, input.IssueTypeId);
        var ticket = await _ticketManager.CreateAsync(
            input.Subject,
            input.Description,
            input.Priority,
            input.RequesterUserId,
            input.RequesterContact,
            input.ProjectId,
            input.CategoryId,
            input.PrimaryChatSessionId,
            input.ChannelOrigin,
            workflowId: workflowId);
        await ApplyIssueAsync(ticket, input.IssueTypeId.HasValue, input.IssueTypeId, input.ParentTicketId.HasValue, input.ParentTicketId);
        if (input.CustomFields.Count > 0)
        {
            await LazyServiceProvider.LazyGetRequiredService<TicketCustomFieldWriter>().SaveAsync(ticket, input.CustomFields);
        }

        await _intakeAttacher.ApplyAsync(
            ticket,
            input.IntakeDraftId,
            expectedChatSessionId: null,
            requireWhenConfigured: input.ProjectId.HasValue);
        await _ticketRepository.InsertAsync(ticket, autoSave: true);
        await _orchestrator.OnTicketCreatedAsync(ToContext(ticket));

        var reloaded = await _ticketRepository.GetAsync(ticket.Id);
        if (assigneeId.HasValue)
        {
            return await AssignInternalAsync(reloaded.Id, assigneeId.Value, manual: true);
        }

        return await StampAttachmentTokensAsync(MapToDto(reloaded));
    }

    [Authorize(TicketingPermissions.Tickets.Create)]
    public virtual async Task<TicketDto> CreateTicketFromChatAsync(CreateTicketFromChatInput input)
    {
        // Transcript export + ConversationLink wiring are deferred until Chat exposes
        // IChatTranscriptExporter / ConversationLink APIs; the ticket is created with
        // PrimaryChatSessionId set so the link is traceable.
        await TicketProjectSelection.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var ticket = await _ticketManager.CreateAsync(
            input.Subject,
            input.Description ?? string.Empty,
            input.Priority,
            input.RequesterUserId,
            requesterContact: null,
            input.ProjectId,
            input.CategoryId,
            input.PrimaryChatSessionId,
            TicketChannelOrigin.Chat);

        await _intakeAttacher.ApplyAsync(
            ticket,
            input.IntakeDraftId,
            expectedChatSessionId: input.PrimaryChatSessionId,
            requireWhenConfigured: false);
        await _ticketRepository.InsertAsync(ticket, autoSave: true);
        await _orchestrator.OnTicketCreatedAsync(ToContext(ticket));

        var reloaded = await _ticketRepository.GetAsync(ticket.Id);
        return await StampAttachmentTokensAsync(MapToDto(reloaded));
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<TicketDto> UpdateAsync(Guid id, UpdateTicketInput input)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var previousSubject = ticket.Subject;
        var previousDescription = ticket.Description;
        var previousProject = ticket.ProjectId;
        var previousCategory = ticket.CategoryId;
        ticket.SetSubject(input.Subject);
        ticket.SetDescription(input.Description);
        ticket.SetProjectCategory(input.ProjectId, input.CategoryId);
        await ApplyIssueAsync(ticket, input.SetIssueType, input.IssueTypeId, input.SetParent, input.ParentTicketId);
        if (input.SetCustomFields)
        {
            await LazyServiceProvider.LazyGetRequiredService<TicketCustomFieldWriter>().SaveAsync(ticket, input.CustomFields);
        }

        await _ticketRepository.UpdateAsync(ticket);
        await PublishFieldChangeAsync(ticket, TicketAutomationField.Subject, previousSubject, ticket.Subject);
        await PublishFieldChangeAsync(ticket, TicketAutomationField.Description, previousDescription, ticket.Description);
        await PublishFieldChangeAsync(ticket, TicketAutomationField.Project, previousProject?.ToString(), ticket.ProjectId?.ToString());
        await PublishFieldChangeAsync(ticket, TicketAutomationField.Category, previousCategory?.ToString(), ticket.CategoryId?.ToString());
        return await StampAttachmentTokensAsync(await FillIssueAsync(MapToDto(ticket), ticket));
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<TicketDto> SetRequesterAsync(Guid id, Guid? requesterUserId)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        ticket.SetRequester(requesterUserId);
        await _ticketRepository.UpdateAsync(ticket, autoSave: true);
        return await StampAttachmentTokensAsync(await FillIssueAsync(MapToDto(ticket), ticket));
    }

    [Authorize(TicketingPermissions.Tickets.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await GetAccessibleTicketAsync(id);
        await _ticketRepository.DeleteAsync(id);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> StartAsync(Guid id) => await ApplyTransitionAsync(id, t => _ticketManager.Start(t));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> MarkWaitingAsync(Guid id, Guid waitingStatusId)
        => await ApplyTransitionAsync(id, t => _ticketManager.MarkWaiting(t, waitingStatusId));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> ResumeAsync(Guid id) => await ApplyTransitionAsync(id, t => _ticketManager.Resume(t));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> ResolveAsync(Guid id, ResolveTicketInput input)
        => await ApplyTransitionAsync(id, t => _ticketManager.Resolve(t, input.ResolutionNote));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> ReopenAsync(Guid id) => await ApplyTransitionAsync(id, t => _ticketManager.Reopen(t));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> CloseAsync(Guid id) => await ApplyTransitionAsync(id, t => _ticketManager.Close(t));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> CancelAsync(Guid id) => await ApplyTransitionAsync(id, t => _ticketManager.Cancel(t));

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual Task<TicketDto> TransitionAsync(Guid id, Guid toStatusId)
        => SubmitTransitionAsync(id, new SubmitTicketTransitionInput { ToStatusId = toStatusId });

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketTransitionScreenDto> GetTransitionScreenAsync(Guid id, Guid toStatusId)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        var screens = LazyServiceProvider.LazyGetRequiredService<TicketTransitionScreenService>();
        return await screens.DescribeAsync(ticket, toStatusId);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketDto> SubmitTransitionAsync(Guid id, SubmitTicketTransitionInput input)
    {
        var screens = LazyServiceProvider.LazyGetRequiredService<TicketTransitionScreenService>();
        TransitionScreenPreparation? prepared = null;
        var wroteComment = !string.IsNullOrWhiteSpace(input.Comment);
        var updated = await ApplyTransitionAsync(
            id,
            ticket =>
            {
                if (wroteComment)
                {
                    _ticketManager.AddComment(ticket, HelpDeskMessageSenderKind.Operator, input.Comment!, isInternalNote: false);
                }

                ticket.TransitionTo(
                    input.ToStatusId,
                    Clock.Now,
                    CurrentUser.Id,
                    prepared?.Grants,
                    input.Comment,
                    input.Fields,
                    prepared?.RequiredFieldNames);
            },
            async ticket => prepared = await screens.PrepareAsync(ticket, input),
            async ticket =>
            {
                await screens.SaveFormAsync(ticket, prepared?.FormKey, input.Fields);
                if (wroteComment)
                {
                    await LazyServiceProvider.LazyGetRequiredService<TicketMentionNotifier>().NotifyAsync(ticket, input.Comment);
                    await _orchestrator.OnCommentAddedAsync(ToContext(ticket), ticket.Comments.OrderBy(comment => comment.CreationTime).Last().Id, false);
                }
            });
        return updated;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketTransitionOptionDto>> GetAvailableTransitionsAsync(Guid id)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        var workflow = ticket.RequireWorkflow();
        var current = ticket.RequireStatus();
        var options = new List<TicketTransitionOptionDto>();
        foreach (var transition in workflow.Transitions.Where(item => item.FromStatusId == null || item.FromStatusId == current.Id))
        {
            if (!string.IsNullOrWhiteSpace(transition.RequiredPermission)
                && !await LazyServiceProvider.LazyGetRequiredService<IPermissionChecker>().IsGrantedAsync(transition.RequiredPermission))
            {
                continue;
            }

            var target = workflow.GetStatus(transition.ToStatusId);
            options.Add(new TicketTransitionOptionDto
            {
                ToStatusId = target.Id,
                Name = transition.Name,
                ToStatusName = ResolveStatusName(target),
                Color = target.Color,
                RequiresScreen = transition.RequireComment || transition.FormDefinitionId.HasValue,
                RequireComment = transition.RequireComment,
                FormDefinitionId = transition.FormDefinitionId
            });
        }

        return options;
    }

    [Authorize(TicketingPermissions.Assign)]
    public virtual async Task<TicketDto> AssignAsync(Guid id, Guid agentId)
        => await AssignInternalAsync(id, agentId, manual: true);

    [Authorize(TicketingPermissions.Assign)]
    public virtual async Task<TicketDto> ClaimAsync(Guid id)
    {
        var agentId = CurrentUser.GetId();
        if (!await _presenceService.HasCapacityAsync(agentId))
        {
            throw new BusinessException(TicketingErrorCodes.AssigneeCapacityExceeded);
        }

        return await AssignInternalAsync(id, agentId, manual: false);
    }

    [Authorize(TicketingPermissions.Assign)]
    public virtual async Task<TicketDto> ReassignAsync(Guid id, Guid agentId)
        => await AssignInternalAsync(id, agentId, manual: true);

    [Authorize(TicketingPermissions.Assign)]
    public virtual async Task<List<TicketAgentOptionDto>> GetAssignmentCandidatesAsync(Guid id)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        var current = ticket.RequireStatus();
        if (!TicketAssignment.CanChangeAssignee(current.IsFinal, current.IsCancelled))
        {
            return [];
        }

        var pool = await ResolveAssignmentPoolAsync(ticket);
        var candidateIds = pool.UserIds
            .Where(userId => userId != Guid.Empty && userId != ticket.AssignedAgentId)
            .ToList();
        if (candidateIds.Count == 0)
        {
            return [];
        }

        var users = await _userRepository.GetListByIdsAsync(candidateIds);
        return users
            .Where(user => user.IsActive)
            .Select(user => new TicketAgentOptionDto
            {
                UserId = user.Id,
                DisplayName = FormatAgentName(user)
            })
            .OrderBy(option => option.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    [Authorize(TicketingPermissions.Assign)]
    public virtual async Task<List<TicketAgentOptionDto>> GetCreateAssigneeOptionsAsync()
    {
        var users = await _userRepository.GetListAsync(maxResultCount: 200);
        return users
            .Where(user => user.IsActive)
            .Select(user => new TicketAgentOptionDto
            {
                UserId = user.Id,
                DisplayName = FormatAgentName(user)
            })
            .OrderBy(option => option.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    [Authorize(TicketingPermissions.Escalate)]
    public virtual async Task<TicketDto> ReferToOrganizationUnitAsync(Guid id, ReferToOuInput input)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        if (input.TargetOrganizationUnitId == Guid.Empty
            || input.TargetOrganizationUnitId == ticket.OrganizationUnitId)
        {
            throw new BusinessException(TicketingErrorCodes.SameOrganizationUnit);
        }

        var organizationUnits = LazyServiceProvider.LazyGetRequiredService<IOrganizationUnitRepository>();
        await organizationUnits.GetAsync(input.TargetOrganizationUnitId);
        _ticketManager.ReferToOrganizationUnit(ticket, input.TargetOrganizationUnitId, input.Reason);
        await _ticketRepository.UpdateAsync(ticket);
        return await StampAttachmentTokensAsync(MapToDto(ticket));
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<TicketDto> SetPriorityAsync(Guid id, TicketPriority priority)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        var previous = ticket.Priority;
        _ticketManager.SetPriority(ticket, priority);
        await _ticketRepository.UpdateAsync(ticket);
        await PublishFieldChangeAsync(ticket, TicketAutomationField.Priority, previous.ToString(), ticket.Priority.ToString());
        return await StampAttachmentTokensAsync(MapToDto(ticket));
    }

    protected virtual async Task PublishFieldChangeAsync(
        Ticket ticket,
        TicketAutomationField field,
        string? previous,
        string? current)
    {
        if (string.Equals(previous ?? string.Empty, current ?? string.Empty, StringComparison.Ordinal))
        {
            return;
        }

        var engine = LazyServiceProvider?.LazyGetService<IUserTicketAutomationEngine>();
        if (engine == null)
        {
            return;
        }

        await engine.EvaluateAsync(new TicketAutomationSignal
        {
            TicketId = ticket.Id,
            Trigger = TicketAutomationTriggerKind.FieldChanged,
            ChangedField = field,
            PreviousValue = previous,
            CurrentValue = current
        });
    }

    protected virtual async Task<TicketDto> ApplyTransitionAsync(
        Guid id,
        Action<Ticket> apply,
        Func<Ticket, Task>? before = null,
        Func<Ticket, Task>? after = null)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        var from = ticket.RequireStatus();
        if (before != null)
        {
            await before(ticket);
        }

        apply(ticket);
        var to = ticket.RequireStatus();
        await _ticketRepository.UpdateAsync(ticket);
        await _unitOfWorkManager.Current!.SaveChangesAsync();
        if (after != null)
        {
            await after(ticket);
        }

        await _orchestrator.OnTransitionAsync(ToContext(ticket), new TicketWorkflowTransitionInfo
        {
            FromStatusId = from.Id,
            ToStatusId = to.Id,
            FromPausesSla = from.PausesSla,
            ToPausesSla = to.PausesSla,
            ToStopsSla = to.StopsSla,
            ToIsFinal = to.IsFinal,
            ToKey = to.Key ?? string.Empty
        });
        await PublishMovedAsync(ticket, from.Id);
        return await StampAttachmentTokensAsync(MapToDto(ticket));
    }

    /// <summary>
    /// One shared publish for a column change. A drag in the same unit of work
    /// calls <see cref="ITicketMovedPublisher"/> and the two calls merge.
    /// </summary>
    protected virtual async Task PublishMovedAsync(Ticket ticket, Guid previousWorkflowStatusId)
    {
        var publisher = LazyServiceProvider?.LazyGetService<ITicketMovedPublisher>();
        if (publisher == null)
        {
            return;
        }

        await publisher.PublishAsync(TicketMovedPublicationMapper.From(ticket, previousWorkflowStatusId, occurredAt: Clock.Now));
    }

    protected virtual async Task<TicketDto> AssignInternalAsync(Guid id, Guid agentId, bool manual)
    {
        var ticket = await GetAccessibleTicketAsync(id);
        if (manual)
        {
            await EnsureAssigneeEligibleAsync(ticket, agentId);
        }

        var previousAgent = ticket.AssignedAgentId;

        if (ticket.RequireStatus().IsInitial)
        {
            _ticketManager.Assign(ticket, agentId, ticket.OrganizationUnitId);
        }
        else
        {
            _ticketManager.Reassign(ticket, agentId, ticket.OrganizationUnitId);
        }

        await _ticketRepository.UpdateAsync(ticket);
        await _unitOfWorkManager.Current.SaveChangesAsync();
        await _orchestrator.OnAssignmentChangedAsync(ToContext(ticket), previousAgent);
        return await StampAttachmentTokensAsync(MapToDto(ticket));
    }

    /// <summary>
    /// Project access grants define the agent set when the project is restricted.
    /// Otherwise the ticket's team members are used. An unrestricted ticket falls back
    /// to active users so an administrator can still pick someone else.
    /// Online presence is not required: manual assignment already accepts an offline agent.
    /// </summary>
    protected virtual async Task<AssignmentPool> ResolveAssignmentPoolAsync(Ticket ticket)
    {
        var userIds = new HashSet<Guid>();
        if (ticket.ProjectId is Guid projectId && projectId != Guid.Empty)
        {
            var grants = await LazyServiceProvider
                .LazyGetRequiredService<IHelpDeskProjectAccessGrantRepository>()
                .GetListByProjectAsync(projectId);
            if (grants.Count > 0)
            {
                var members = LazyServiceProvider.LazyGetRequiredService<IOuMemberResolver>();
                foreach (var grant in grants)
                {
                    switch (grant.PrincipalKind)
                    {
                        case HelpDeskProjectAccessPrincipalKind.User:
                            userIds.Add(grant.PrincipalId);
                            break;
                        case HelpDeskProjectAccessPrincipalKind.Role:
                            foreach (var userId in await _userRepository.GetUserIdListByRoleIdAsync(grant.PrincipalId))
                            {
                                userIds.Add(userId);
                            }

                            break;
                        case HelpDeskProjectAccessPrincipalKind.OrganizationUnit:
                            foreach (var userId in await members.GetMemberUserIdsAsync(grant.PrincipalId, ticket.TenantId))
                            {
                                userIds.Add(userId);
                            }

                            break;
                    }
                }

                return new AssignmentPool(Restricted: true, userIds);
            }
        }

        if (ticket.OrganizationUnitId is Guid organizationUnitId)
        {
            var members = await LazyServiceProvider
                .LazyGetRequiredService<IOuMemberResolver>()
                .GetMemberUserIdsAsync(organizationUnitId, ticket.TenantId);
            if (members.Count > 0)
            {
                return new AssignmentPool(Restricted: true, members.ToHashSet());
            }
        }

        var users = await _userRepository.GetListAsync(maxResultCount: 200);
        foreach (var user in users)
        {
            if (user.IsActive)
            {
                userIds.Add(user.Id);
            }
        }

        return new AssignmentPool(Restricted: false, userIds);
    }

    protected virtual async Task EnsureCanAssignAsync()
    {
        var authorization = LazyServiceProvider.LazyGetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(null!, null, TicketingPermissions.Assign);
        if (!result.Succeeded)
        {
            throw new AbpAuthorizationException("Authorization failed! Given policy has not granted.");
        }
    }

    protected virtual async Task EnsureAssigneeEligibleAsync(Ticket ticket, Guid agentId)
    {
        if (agentId == Guid.Empty || agentId == ticket.AssignedAgentId)
        {
            throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible);
        }

        var user = await _userRepository.FindAsync(agentId);
        if (user == null || !user.IsActive)
        {
            throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible);
        }

        var pool = await ResolveAssignmentPoolAsync(ticket);
        if (pool.Restricted && !pool.UserIds.Contains(agentId))
        {
            throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible);
        }
    }

    protected static string FormatAgentName(IdentityUser user)
    {
        var name = $"{user.Name} {user.Surname}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
    }

    protected readonly record struct AssignmentPool(bool Restricted, HashSet<Guid> UserIds);

    protected virtual async Task<Ticket> GetAccessibleTicketAsync(Guid id)
    {
        var ticket = await _ticketRepository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
        await BindAsync(ticket);
        return ticket;
    }

    protected virtual IEnumerable<Ticket> ApplyFilters(IEnumerable<Ticket> tickets, GetTicketsInput input)
    {
        var query = tickets.AsEnumerable();

        if (input.ProjectId.HasValue)
        {
            query = query.Where(t => t.ProjectId == input.ProjectId.Value);
        }

        if (input.WorkQueueId.HasValue)
        {
            query = query.Where(t => t.WorkQueueId == input.WorkQueueId.Value);
        }

        if (input.SlaStatus.HasValue)
        {
            query = query.Where(t => t.SlaStatus == input.SlaStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            query = query.Where(t =>
                t.Subject.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                t.Number.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(input.Number))
        {
            query = query.Where(t => t.Number.Contains(input.Number, StringComparison.OrdinalIgnoreCase));
        }

        return query;
    }

    protected virtual TicketAutomationContext ToContext(Ticket ticket)
    {
        return new TicketAutomationContext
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
            CreatedAt = ticket.CreationTime
        };
    }

    protected virtual async Task<TicketDto> StampAttachmentTokensAsync(TicketDto dto)
    {
        await ApplyPersonNamesAsync(dto);
        var files = LazyServiceProvider?.LazyGetService<IFileStorageIntegrationService>();
        if (files == null || dto.Comments == null)
        {
            return dto;
        }

        await TicketAttachmentLink.StampAsync(files, dto.Comments);
        return dto;
    }

    /// <summary>The ticket's project name for the detail view, or null when it has none or it was removed.</summary>
    protected virtual async Task<string?> FindProjectNameAsync(Guid? projectId)
    {
        if (projectId is not Guid id || id == Guid.Empty)
        {
            return null;
        }

        var projects = LazyServiceProvider.LazyGetRequiredService<IHelpDeskProjectRepository>();
        var project = await projects.FindAsync(id, includeDetails: false);
        return project?.Name;
    }

    protected virtual async Task<string?> FindOrganizationUnitNameAsync(Guid? organizationUnitId)
    {
        if (organizationUnitId is not Guid id || id == Guid.Empty)
        {
            return null;
        }

        var units = LazyServiceProvider.LazyGetService<IOrganizationUnitRepository>();
        if (units == null)
        {
            return null;
        }

        var unit = await units.FindAsync(id);
        return string.IsNullOrWhiteSpace(unit?.DisplayName) ? null : unit.DisplayName;
    }

    protected virtual TicketDto MapToDto(Ticket ticket)
    {
        var dto = new TicketDto
        {
            Id = ticket.Id,
            TenantId = ticket.TenantId,
            Number = ticket.Number,
            Subject = ticket.Subject,
            Description = ticket.Description,
            RequesterUserId = ticket.RequesterUserId,
            RequesterContact = ticket.RequesterContact,
            BoardRank = ticket.BoardRank,
            Priority = ticket.Priority,
            ChannelOrigin = ticket.ChannelOrigin,
            ProjectId = ticket.ProjectId,
            IssueTypeId = ticket.IssueTypeId,
            ParentTicketId = ticket.ParentTicketId,
            SprintId = ticket.SprintId,
            StoryPoints = ticket.StoryPoints,
            OriginalEstimateMinutes = ticket.OriginalEstimateMinutes,
            CategoryId = ticket.CategoryId,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = ticket.WorkQueueId,
            AssignedAgentId = ticket.AssignedAgentId,
            PrimaryChatSessionId = ticket.PrimaryChatSessionId,
            ResponseDueAt = SanitizeDueAt(ticket.ResponseDueAt),
            ResolutionDueAt = SanitizeDueAt(ticket.ResolutionDueAt),
            FirstRespondedAt = ticket.FirstRespondedAt,
            ResolvedAt = ticket.ResolvedAt,
            ClosedAt = ticket.ClosedAt,
            SlaStatus = ticket.SlaStatus,
            RemainingEstimateMinutes = ticket.RemainingEstimateMinutes,
            TimeSpentMinutes = ticket.TimeSpentMinutes,
            PaymentState = ticket.ReadPaymentState(),
            CreationTime = ticket.CreationTime,
            CreatorId = ticket.CreatorId,
            LastModificationTime = ticket.LastModificationTime,
            LastModifierId = ticket.LastModifierId,
            IsDeleted = ticket.IsDeleted,
            DeleterId = ticket.DeleterId,
            DeletionTime = ticket.DeletionTime,
            Comments = ticket.Comments.Select(MapCommentToDto).ToList()
        };
        TicketIntakeDisplay.Copy(ticket, dto);
        ApplyStatus(ticket, null, dto);
        return dto;
    }

    protected virtual TicketListDto MapToListDto(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus>? statuses = null)
    {
        var dto = new TicketListDto
        {
            Id = ticket.Id,
            Number = ticket.Number,
            Subject = ticket.Subject,
            BoardRank = ticket.BoardRank,
            Priority = ticket.Priority,
            OrganizationUnitId = ticket.OrganizationUnitId,
            WorkQueueId = ticket.WorkQueueId,
            AssignedAgentId = ticket.AssignedAgentId,
            RequesterUserId = ticket.RequesterUserId,
            SlaStatus = ticket.SlaStatus,
            ResponseDueAt = SanitizeDueAt(ticket.ResponseDueAt),
            ResolutionDueAt = SanitizeDueAt(ticket.ResolutionDueAt),
            CreationTime = ticket.CreationTime,
            PaymentState = ticket.ReadPaymentState(),
            IssueTypeId = ticket.IssueTypeId,
            ParentTicketId = ticket.ParentTicketId,
            ProjectId = ticket.ProjectId,
            SprintId = ticket.SprintId,
            StoryPoints = ticket.StoryPoints,
            OriginalEstimateMinutes = ticket.OriginalEstimateMinutes
        };
        ApplyStatus(ticket, statuses, dto);
        return dto;
    }

    protected virtual async Task BindAsync(Ticket ticket)
    {
        if (ticket.TryGetBoundStatus() != null)
        {
            return;
        }

        var workflows = LazyServiceProvider.LazyGetRequiredService<ITicketWorkflowRepository>();
        var workflow = await workflows.FindByStatusIdAsync(ticket.WorkflowStatusId);
        if (workflow != null)
        {
            ticket.Bind(workflow);
        }
    }

    protected virtual async Task<IReadOnlyDictionary<Guid, TicketWorkflowStatus>> LoadStatusesAsync(IEnumerable<Ticket> tickets)
    {
        var missing = tickets.Where(ticket => ticket.TryGetBoundStatus() == null).Select(ticket => ticket.WorkflowStatusId).Distinct().ToList();
        if (missing.Count == 0)
        {
            return new Dictionary<Guid, TicketWorkflowStatus>();
        }

        var workflows = LazyServiceProvider.LazyGetRequiredService<ITicketWorkflowRepository>();
        var found = await workflows.GetStatusesByIdsAsync(missing);
        return found.ToDictionary(status => status.Id);
    }

    protected virtual void ApplyStatus(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus>? statuses, TicketDto dto)
    {
        var status = ResolveStatus(ticket, statuses);
        dto.WorkflowStatusId = ticket.WorkflowStatusId;
        if (status == null)
        {
            return;
        }

        dto.WorkflowStatusName = ResolveStatusName(status);
        dto.WorkflowStatusColor = status.Color;
        dto.PortalLabel = ResolvePortalLabel(status);
        dto.PausesSla = status.PausesSla;
        dto.StopsSla = status.StopsSla;
        dto.IsFinal = status.IsFinal;
        dto.IsCancelled = status.IsCancelled;
        dto.IsInitial = status.IsInitial;
        dto.IsWaiting = status.PausesSla;
        dto.IsTerminal = status.IsFinal || status.IsCancelled;
    }

    protected virtual void ApplyStatus(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus>? statuses, TicketListDto dto)
    {
        var status = ResolveStatus(ticket, statuses);
        dto.WorkflowStatusId = ticket.WorkflowStatusId;
        if (status == null)
        {
            return;
        }

        dto.WorkflowStatusName = ResolveStatusName(status);
        dto.WorkflowStatusColor = status.Color;
        dto.PortalLabel = ResolvePortalLabel(status);
        dto.PausesSla = status.PausesSla;
        dto.StopsSla = status.StopsSla;
        dto.IsFinal = status.IsFinal;
        dto.IsCancelled = status.IsCancelled;
        dto.IsWaiting = status.PausesSla;
        dto.IsTerminal = status.IsFinal || status.IsCancelled;
    }

    protected virtual TicketWorkflowStatus? ResolveStatus(Ticket ticket, IReadOnlyDictionary<Guid, TicketWorkflowStatus>? statuses)
    {
        var bound = ticket.TryGetBoundStatus();
        if (bound != null)
        {
            return bound;
        }

        return statuses != null && statuses.TryGetValue(ticket.WorkflowStatusId, out var status) ? status : null;
    }

    protected virtual string ResolveStatusName(TicketWorkflowStatus status) =>
        status.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", Localize);

    protected virtual string ResolvePortalLabel(TicketWorkflowStatus status) =>
        status.PortalLabel.Resolve(CultureInfo.CurrentUICulture.Name, "en", Localize);

    protected virtual string? Localize(string key)
    {
        try
        {
            return L[key];
        }
        catch (Exception)
        {
            return null;
        }
    }

    protected static bool HasSentinelSlaDue(Ticket ticket) =>
        IsSentinelDueAt(ticket.ResponseDueAt) || IsSentinelDueAt(ticket.ResolutionDueAt);

    protected static bool IsSentinelDueAt(DateTime? value) =>
        value.HasValue && value.Value >= DateTime.MaxValue.AddDays(-1);

    protected static DateTime? SanitizeDueAt(DateTime? value) =>
        IsSentinelDueAt(value) ? null : value;

    protected virtual TicketCommentDto MapCommentToDto(TicketComment comment)
    {
        return new TicketCommentDto
        {
            Id = comment.Id,
            TicketId = comment.TicketId,
            SenderKind = comment.SenderKind,
            Body = comment.Body,
            IsInternalNote = comment.IsInternalNote,
            AuthorUserId = comment.AuthorUserId,
            CreationTime = comment.CreationTime,
            CreatorId = comment.CreatorId,
            Attachments = comment.Attachments.Select(a => new TicketAttachmentDto
            {
                FileId = a.FileId,
                FileName = a.FileName,
                FileSize = a.FileSize,
                MimeType = a.MimeType,
                AttachedAt = a.AttachedAt,
                Url = TicketAttachmentLink.DownloadPath(a.FileId)
            }).ToList()
        };
    }

    protected virtual async Task<Dictionary<Guid, TicketIssueType>> IssueTypeNamesAsync(IEnumerable<Ticket> tickets)
    {
        var ids = tickets.Where(ticket => ticket.IssueTypeId.HasValue).Select(ticket => ticket.IssueTypeId!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await LazyServiceProvider.LazyGetRequiredService<ITicketIssueTypeRepository>().GetListAsync(type => ids.Contains(type.Id));
        return found.ToDictionary(type => type.Id);
    }

    protected virtual async Task<Guid?> ResolveIssueWorkflowAsync(Guid? projectId, Guid? issueTypeId)
    {
        if (!projectId.HasValue || !issueTypeId.HasValue)
        {
            return null;
        }

        await LazyServiceProvider.LazyGetRequiredService<TicketIssueTypeDefaults>().EnsureAsync(projectId.Value);
        var type = await LazyServiceProvider.LazyGetRequiredService<ITicketIssueTypeRepository>().FindAsync(issueTypeId.Value);
        if (type == null || type.ProjectId != projectId)
        {
            throw new BusinessException(TicketingErrorCodes.IssueTypeProjectRequired);
        }

        return type.DefaultWorkflowId;
    }

    protected virtual Task ApplyIssueAsync(Ticket ticket, bool setType, Guid? issueTypeId, bool setParent, Guid? parentTicketId)
    {
        if (!setType && !setParent)
        {
            return Task.CompletedTask;
        }

        return LazyServiceProvider.LazyGetRequiredService<TicketIssueLinkApplier>().ApplyAsync(ticket, setType, issueTypeId, setParent, parentTicketId);
    }

    protected virtual async Task<IReadOnlyCollection<Guid>?> CustomFieldTicketIdsAsync(GetTicketsInput input)
    {
        if (string.IsNullOrWhiteSpace(input.CustomFieldKey))
        {
            return null;
        }

        return await LazyServiceProvider.LazyGetRequiredService<ITicketCustomFieldIndexRepository>().FindTicketIdsAsync(
            input.CustomFieldKey,
            input.CustomFieldText,
            input.CustomFieldNumeric,
            input.CustomFieldDate,
            input.CustomFieldGuid);
    }

    protected virtual async Task<TicketDto> FillIssueAsync(TicketDto dto, Ticket ticket)
    {
        dto.IssueTypeId = ticket.IssueTypeId;
        dto.ParentTicketId = ticket.ParentTicketId;
        if (LazyServiceProvider == null)
        {
            return dto;
        }

        if (ticket.IssueTypeId is Guid typeId)
        {
            var type = await LazyServiceProvider.LazyGetRequiredService<ITicketIssueTypeRepository>().FindAsync(typeId);
            if (type != null)
            {
                dto.IssueTypeKey = type.Key;
                dto.IssueTypeName = type.Name;
                dto.IssueTypeIcon = type.Icon;
                dto.IssueTypeColor = type.Color;
                dto.CustomFieldFormKey = type.CustomFieldFormKey;
            }
        }

        if (ticket.ParentTicketId is Guid parentId)
        {
            dto.ParentTicketNumber = (await _ticketRepository.FindAsync(parentId))?.Number;
        }

        dto.CustomFields = await LazyServiceProvider.LazyGetRequiredService<TicketCustomFieldWriter>().ReadAsync(ticket);
        return dto;
    }
}
