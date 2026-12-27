using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Services;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;

/// <summary>
/// Domain service for ticket lifecycle. Guards live on the <see cref="Ticket"/> aggregate;
/// this manager handles creation (numbering) and provides a single entry point for
/// transitions so application services don't touch aggregate internals directly.
/// </summary>
public class TicketManager : DomainService
{
    private readonly ITicketNumberGenerator _numberGenerator;

    protected ICurrentUser CurrentUser => LazyServiceProvider.LazyGetRequiredService<ICurrentUser>();

    public TicketManager(ITicketNumberGenerator numberGenerator)
    {
        _numberGenerator = numberGenerator;
    }

    protected ITicketWorkflowRepository Workflows => LazyServiceProvider.LazyGetRequiredService<ITicketWorkflowRepository>();

    public virtual async Task<TicketWorkflow> ResolveWorkflowAsync(Guid? projectId, CancellationToken cancellationToken = default)
    {
        if (projectId.HasValue)
        {
            var projectWorkflow = await Workflows.FindDefaultForProjectAsync(projectId.Value, cancellationToken);
            if (projectWorkflow != null)
            {
                return projectWorkflow;
            }
        }

        var template = await Workflows.FindDefaultTemplateAsync(cancellationToken);
        if (template != null)
        {
            return template;
        }

        template = DefaultServiceWorkflowFactory.Create(CurrentTenant.Id, GuidGenerator.Create);
        await Workflows.InsertAsync(template, autoSave: true, cancellationToken: cancellationToken);
        return template;
    }

    public virtual async Task<Ticket> CreateAsync(
        string subject,
        string description,
        TicketPriority priority,
        Guid? requesterUserId,
        string? requesterContact = null,
        Guid? projectId = null,
        Guid? categoryId = null,
        Guid? primaryChatSessionId = null,
        TicketChannelOrigin channelOrigin = TicketChannelOrigin.Unknown,
        Guid? workflowId = null,
        CancellationToken cancellationToken = default)
    {
        var number = await NextNumberAsync(projectId, cancellationToken);
        var workflow = workflowId.HasValue
            ? await Workflows.GetAsync(workflowId.Value, cancellationToken: cancellationToken)
            : await ResolveWorkflowAsync(projectId, cancellationToken);
        var ticket = new Ticket(
            GuidGenerator.Create(),
            number,
            subject,
            description,
            priority,
            requesterUserId,
            requesterContact,
            CurrentTenant.Id,
            workflow,
            projectId,
            categoryId,
            primaryChatSessionId,
            channelOrigin);
        var assigner = LazyServiceProvider?.LazyGetService<TicketBoardRankAssigner>();
        if (assigner != null)
        {
            await assigner.AssignInitialAsync(ticket, cancellationToken);
        }

        return ticket;
    }

    protected virtual async Task<string> NextNumberAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        var key = await FindProjectKeyAsync(projectId, cancellationToken);
        if (string.IsNullOrEmpty(key) || !projectId.HasValue)
        {
            return await _numberGenerator.GenerateAsync(cancellationToken);
        }

        return await _numberGenerator.GenerateForProjectAsync(key, projectId.Value, cancellationToken);
    }

    protected virtual async Task<string?> FindProjectKeyAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        if (!projectId.HasValue || LazyServiceProvider == null)
        {
            return null;
        }

        var projects = LazyServiceProvider.LazyGetService<IHelpDeskProjectRepository>();
        if (projects == null)
        {
            return null;
        }

        var project = await projects.FindAsync(projectId.Value, cancellationToken: cancellationToken);
        return string.IsNullOrWhiteSpace(project?.Key) ? null : project.Key;
    }

    public virtual void Assign(Ticket ticket, Guid agentId, Guid? organizationUnitId, Guid? actorUserId = null)
        => ticket.Assign(agentId, organizationUnitId, Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Reassign(Ticket ticket, Guid agentId, Guid? organizationUnitId, Guid? actorUserId = null)
        => ticket.Reassign(agentId, organizationUnitId, Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Start(Ticket ticket, Guid? actorUserId = null)
        => ticket.Start(Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void MarkWaiting(Ticket ticket, Guid waitingStatusId, Guid? actorUserId = null)
        => ticket.MarkWaiting(waitingStatusId, Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Resume(Ticket ticket, Guid? actorUserId = null)
        => ticket.Resume(Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Resolve(Ticket ticket, string resolutionNote, Guid? resolverUserId = null)
        => ticket.Resolve(resolutionNote, resolverUserId ?? CurrentUser?.Id, Clock.Now);

    public virtual void Reopen(Ticket ticket, Guid? actorUserId = null)
        => ticket.Reopen(Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Close(Ticket ticket, Guid? actorUserId = null)
        => ticket.Close(Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Cancel(Ticket ticket, Guid? actorUserId = null)
        => ticket.Cancel(Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void SetPriority(Ticket ticket, TicketPriority priority, Guid? actorUserId = null)
        => ticket.SetPriority(priority, Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual void Route(Ticket ticket, Guid? organizationUnitId, Guid? workQueueId = null, Guid? actorUserId = null)
        => ticket.Route(organizationUnitId, Clock.Now, actorUserId ?? CurrentUser?.Id, workQueueId);

    public virtual void ReferToOrganizationUnit(Ticket ticket, Guid targetOrganizationUnitId, string reason, Guid? actorUserId = null)
        => ticket.ReferToOrganizationUnit(targetOrganizationUnitId, reason, Clock.Now, actorUserId ?? CurrentUser?.Id);

    public virtual TicketComment AddComment(
        Ticket ticket,
        HelpDeskMessageSenderKind senderKind,
        string body,
        bool isInternalNote,
        Guid? authorUserId = null)
    {
        var isFirstPublicReply = !isInternalNote
            && ticket.FirstRespondedAt == null
            && senderKind is HelpDeskMessageSenderKind.Operator or HelpDeskMessageSenderKind.Ai;

        return ticket.AddComment(
            GuidGenerator.Create(),
            senderKind,
            body,
            isInternalNote,
            Clock.Now,
            authorUserId ?? CurrentUser?.Id,
            isFirstPublicReply);
    }
}
