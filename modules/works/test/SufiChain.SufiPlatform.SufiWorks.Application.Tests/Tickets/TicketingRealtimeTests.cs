using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Realtime;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Tickets;

public class TicketingRealtimeTests
{
    [Fact]
    public void Groups_keep_each_tenant_and_project_apart()
    {
        var ticketId = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var projectA = Guid.NewGuid();

        TicketingRealtimeGroups.Ticket(tenantA, ticketId).ShouldNotBe(TicketingRealtimeGroups.Ticket(tenantB, ticketId));
        TicketingRealtimeGroups.Ticket(tenantA, ticketId).ShouldNotBe(TicketingRealtimeGroups.Ticket(null, ticketId));
        TicketingRealtimeGroups.Project(tenantA, projectA).ShouldNotBe(TicketingRealtimeGroups.Project(tenantA, null));
        TicketingRealtimeGroups.Project(tenantA, Guid.Empty).ShouldBe(TicketingRealtimeGroups.Project(tenantA, null));
    }

    [Fact]
    public void A_project_move_includes_the_previous_project_group()
    {
        var tenantId = Guid.NewGuid();
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var stayed = new TicketingRealtimeEventDto { TenantId = tenantId, ProjectId = to };
        var moved = new TicketingRealtimeEventDto
        {
            TenantId = tenantId,
            ProjectId = to,
            PreviousProjectId = from,
            LeftProject = true
        };
        var cleared = new TicketingRealtimeEventDto
        {
            TenantId = tenantId,
            ProjectId = null,
            PreviousProjectId = from,
            LeftProject = true
        };

        TicketingRealtimeGroups.ProjectAudiences(stayed).ShouldBe([
            TicketingRealtimeGroups.Project(tenantId, to)
        ]);
        TicketingRealtimeGroups.ProjectAudiences(moved).ShouldBe([
            TicketingRealtimeGroups.Project(tenantId, to),
            TicketingRealtimeGroups.Project(tenantId, from)
        ]);
        TicketingRealtimeGroups.ProjectAudiences(cleared).ShouldBe([
            TicketingRealtimeGroups.Project(tenantId, null),
            TicketingRealtimeGroups.Project(tenantId, from)
        ]);
    }

    [Fact]
    public void Status_change_and_move_keep_their_own_kind()
    {
        var when = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
        var ticketId = Guid.NewGuid();
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var changed = TicketingRealtimeEvents.Transitioned(new TicketStatusChangedEto
        {
            TicketId = ticketId,
            TicketNumber = "T-1",
            TenantId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            PreviousWorkflowStatusId = from,
            NewWorkflowStatusId = to,
            OccurredAt = when
        });
        var moved = TicketingRealtimeEvents.Moved(new TicketMovedEto
        {
            TicketId = ticketId,
            TicketNumber = "T-1",
            WorkflowStatusId = to,
            PreviousWorkflowStatusId = from,
            FromRank = "a",
            ToRank = "b",
            OccurredAt = when
        });

        changed.Kind.ShouldBe(TicketingRealtimeKind.Transitioned);
        changed.PreviousWorkflowStatusId.ShouldBe(from);
        changed.WorkflowStatusId.ShouldBe(to);
        changed.OccurredAt.ShouldBe(when);
        moved.Kind.ShouldBe(TicketingRealtimeKind.Moved);
        moved.WorkflowStatusId.ShouldBe(to);
        moved.Rank.ShouldBe("b");
        TicketingRealtimeEvents.Created(new TicketCreatedEto { TicketId = ticketId, WorkflowStatusId = to }).Kind
            .ShouldBe(TicketingRealtimeKind.Created);
    }

    [Fact]
    public async Task Handler_publishes_create_update_transition_move_and_delete()
    {
        var published = new List<TicketingRealtimeEventDto>();
        var publisher = Substitute.For<ITicketingRealtimePublisher>();
        publisher.PublishAsync(Arg.Do<TicketingRealtimeEventDto>(item => published.Add(item)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var handler = new TicketingRealtimeEventHandler(publisher, NullLogger<TicketingRealtimeEventHandler>.Instance);
        var projectId = Guid.NewGuid();
        var ticket = NewTicket(projectId);
        ticket.SetBoardRank("m");
        var from = Guid.NewGuid();

        await handler.HandleEventAsync(new TicketCreatedEto
        {
            TicketId = ticket.Id,
            TicketNumber = ticket.Number,
            ProjectId = projectId,
            WorkflowStatusId = ticket.WorkflowStatusId
        });
        await handler.HandleEventAsync(new EntityUpdatedEventData<Ticket>(ticket));
        await handler.HandleEventAsync(new TicketStatusChangedEto
        {
            TicketId = ticket.Id,
            TicketNumber = ticket.Number,
            ProjectId = projectId,
            PreviousWorkflowStatusId = from,
            NewWorkflowStatusId = ticket.WorkflowStatusId
        });
        await handler.HandleEventAsync(new TicketMovedEto
        {
            TicketId = ticket.Id,
            TicketNumber = ticket.Number,
            ProjectId = projectId,
            WorkflowStatusId = ticket.WorkflowStatusId,
            PreviousWorkflowStatusId = from,
            FromRank = "a",
            ToRank = "z"
        });
        await handler.HandleEventAsync(new EntityDeletedEventData<Ticket>(ticket));

        published.Select(item => item.Kind).ShouldBe(new[]
        {
            TicketingRealtimeKind.Created,
            TicketingRealtimeKind.Updated,
            TicketingRealtimeKind.Transitioned,
            TicketingRealtimeKind.Moved,
            TicketingRealtimeKind.Deleted
        });
        published[1].Rank.ShouldBe("m");
        published[1].ProjectId.ShouldBe(projectId);
        published[1].LeftProject.ShouldBeFalse();
        published[2].PreviousWorkflowStatusId.ShouldBe(from);
        published[3].Rank.ShouldBe("z");
        published[4].TicketId.ShouldBe(ticket.Id);
        published[4].Rank.ShouldBe("m");
    }

    [Fact]
    public async Task Project_change_tells_the_previous_project_to_drop_the_card()
    {
        var published = new List<TicketingRealtimeEventDto>();
        var publisher = Substitute.For<ITicketingRealtimePublisher>();
        publisher.PublishAsync(Arg.Do<TicketingRealtimeEventDto>(item => published.Add(item)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var handler = new TicketingRealtimeEventHandler(publisher, NullLogger<TicketingRealtimeEventHandler>.Instance);
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var ticket = NewTicket(from);

        ticket.SetProjectCategory(to, null);
        await handler.HandleEventAsync(new EntityUpdatedEventData<Ticket>(ticket));
        ticket.SetSubject("Still there");
        await handler.HandleEventAsync(new EntityUpdatedEventData<Ticket>(ticket));

        published.Count.ShouldBe(2);
        published[0].Kind.ShouldBe(TicketingRealtimeKind.Updated);
        published[0].LeftProject.ShouldBeTrue();
        published[0].PreviousProjectId.ShouldBe(from);
        published[0].ProjectId.ShouldBe(to);
        published[1].LeftProject.ShouldBeFalse();
        published[1].ProjectId.ShouldBe(to);
    }

    [Fact]
    public async Task Project_change_publishes_a_move_for_the_previous_project()
    {
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var ticket = NewTicket(from);

        ticket.SetProjectCategory(to, null);

        var moved = ticket.GetDistributedEvents()
            .Select(entry => entry.EventData)
            .OfType<TicketMovedEto>()
            .Single();
        moved.LeftProject.ShouldBeTrue();
        moved.PreviousProjectId.ShouldBe(from);
        moved.ProjectId.ShouldBe(to);

        var published = new List<TicketingRealtimeEventDto>();
        var publisher = Substitute.For<ITicketingRealtimePublisher>();
        publisher.PublishAsync(Arg.Do<TicketingRealtimeEventDto>(item => published.Add(item)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var handler = new TicketingRealtimeEventHandler(publisher, NullLogger<TicketingRealtimeEventHandler>.Instance);

        await handler.HandleEventAsync(moved);

        published.Count.ShouldBe(1);
        published[0].Kind.ShouldBe(TicketingRealtimeKind.Moved);
        published[0].LeftProject.ShouldBeTrue();
        published[0].PreviousProjectId.ShouldBe(from);
        published[0].ProjectId.ShouldBe(to);
        TicketingRealtimeGroups.ProjectAudiences(published[0])
            .ShouldBe(new[]
            {
                TicketingRealtimeGroups.Project(published[0].TenantId, to),
                TicketingRealtimeGroups.Project(published[0].TenantId, from)
            });
    }

    [Fact]
    public void History_query_returns_the_newest_page_for_one_ticket()
    {
        var ticketId = Guid.NewGuid();
        var other = Guid.NewGuid();
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var rows = new[]
        {
            History(ticketId, start, 1),
            History(ticketId, start.AddHours(2), 2),
            History(ticketId, start.AddHours(1), 3),
            History(other, start.AddHours(5), 4)
        };

        var page = TicketStatusHistoryQuery.ForTicketNewestFirst(rows.AsQueryable(), ticketId).Skip(1).Take(1).ToList();

        page.Count.ShouldBe(1);
        page[0].At.ShouldBe(start.AddHours(1));
        page[0].TicketId.ShouldBe(ticketId);
    }

    [Fact]
    public async Task Join_uses_the_caller_tenant_and_refuses_a_ticket_outside_project_access()
    {
        var tenantId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var allowed = Substitute.For<ITicketingRealtimeAccessChecker>();
        allowed.CanSubscribeToTicketAsync(ticketId, Arg.Any<CancellationToken>()).Returns(true);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        var hub = Hub(allowed, tenant);
        var group = TicketingRealtimeGroups.Ticket(tenantId, ticketId);

        await hub.JoinTicketAsync(ticketId);

        await hub.Groups.Received(1).AddToGroupAsync("connection", group, Arg.Any<CancellationToken>());

        var denied = Substitute.For<ITicketingRealtimeAccessChecker>();
        denied.CanSubscribeToTicketAsync(ticketId, Arg.Any<CancellationToken>()).Returns(false);
        var blocked = Hub(denied, tenant);
        var error = await Should.ThrowAsync<BusinessException>(() => blocked.JoinTicketAsync(ticketId));
        error.Code.ShouldBe(TicketingErrorCodes.RealtimeAccessDenied);
        blocked.Groups.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Publish_reaches_the_ticket_group_and_the_project_group_after_the_unit_of_work()
    {
        var tenantId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var change = new TicketingRealtimeEventDto
        {
            Kind = TicketingRealtimeKind.Updated,
            TicketId = ticketId,
            TenantId = tenantId,
            ProjectId = projectId,
            TicketNumber = "T-9"
        };
        var context = Substitute.For<IHubContext<TicketingHub, ITicketingHubClient>>();
        var clients = Substitute.For<IHubClients<ITicketingHubClient>>();
        var client = Substitute.For<ITicketingHubClient>();
        context.Clients.Returns(clients);
        clients.Group(Arg.Any<string>()).Returns(client);
        var completed = new List<Func<Task>>();
        var uow = Substitute.For<IUnitOfWork>();
        uow.When(item => item.OnCompleted(Arg.Any<Func<Task>>())).Do(call =>
        {
            completed.Add(call.Arg<Func<Task>>());
        });
        var manager = Substitute.For<IUnitOfWorkManager>();
        manager.Current.Returns(uow);
        var publisher = new SignalRTicketingRealtimePublisher(
            context,
            manager,
            NullLogger<SignalRTicketingRealtimePublisher>.Instance);

        await publisher.PublishAsync(change);

        client.ReceivedCalls().ShouldBeEmpty();
        completed.Count.ShouldBe(1);
        await completed[0]();
        await client.Received(2).TicketChanged(change);
        clients.Received(1).Group(TicketingRealtimeGroups.Ticket(tenantId, ticketId));
        clients.Received(1).Group(TicketingRealtimeGroups.Project(tenantId, projectId));
    }

    [Fact]
    public async Task Publish_also_reaches_the_project_the_ticket_left()
    {
        var tenantId = Guid.NewGuid();
        var from = Guid.NewGuid();
        var to = Guid.NewGuid();
        var change = new TicketingRealtimeEventDto
        {
            Kind = TicketingRealtimeKind.Updated,
            TicketId = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = to,
            PreviousProjectId = from,
            LeftProject = true,
            TicketNumber = "T-10"
        };
        var context = Substitute.For<IHubContext<TicketingHub, ITicketingHubClient>>();
        var clients = Substitute.For<IHubClients<ITicketingHubClient>>();
        var client = Substitute.For<ITicketingHubClient>();
        context.Clients.Returns(clients);
        clients.Group(Arg.Any<string>()).Returns(client);
        var manager = Substitute.For<IUnitOfWorkManager>();
        manager.Current.Returns((IUnitOfWork?)null);
        var publisher = new SignalRTicketingRealtimePublisher(
            context,
            manager,
            NullLogger<SignalRTicketingRealtimePublisher>.Instance);

        await publisher.PublishAsync(change);

        await client.Received(3).TicketChanged(change);
        clients.Received(1).Group(TicketingRealtimeGroups.Project(tenantId, to));
        clients.Received(1).Group(TicketingRealtimeGroups.Project(tenantId, from));
    }

    [Fact]
    public async Task A_restricted_agent_cannot_subscribe_to_another_project()
    {
        var projectId = Guid.NewGuid();
        var otherProject = Guid.NewGuid();
        var ticket = NewTicket(projectId);
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, false, Arg.Any<CancellationToken>()).Returns(ticket);
        var permissions = Substitute.For<IPermissionChecker>();
        permissions.IsGrantedAsync(TicketingPermissions.Tickets.Default).Returns(true);
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(true);
        var projects = Substitute.For<IHelpDeskProjectAccessChecker>();
        projects.GetScopeAsync(Arg.Any<CancellationToken>())
            .Returns(HelpDeskProjectAccessScope.Restricted(new[] { projectId }));
        var checker = new TicketingRealtimeAccessChecker(user, permissions, tickets, projects);

        (await checker.CanSubscribeToTicketAsync(ticket.Id)).ShouldBeTrue();
        (await checker.CanSubscribeToProjectAsync(otherProject)).ShouldBeFalse();
        (await checker.CanSubscribeToProjectAsync(null)).ShouldBeFalse();

        user.IsAuthenticated.Returns(false);
        (await checker.CanSubscribeToTicketAsync(ticket.Id)).ShouldBeFalse();
    }

    private static TicketingHub Hub(ITicketingRealtimeAccessChecker access, ICurrentTenant tenant)
    {
        var hub = new TicketingHub(access, tenant)
        {
            Context = Substitute.For<HubCallerContext>(),
            Groups = Substitute.For<IGroupManager>()
        };
        hub.Context.ConnectionId.Returns("connection");
        return hub;
    }

    private static Ticket NewTicket(Guid projectId)
    {
        return new Ticket(
            Guid.NewGuid(),
            "T-HUB",
            "Live",
            "Realtime access",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "qa@offline.test",
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
            projectId);
    }

    private static TicketStatusHistory History(Guid ticketId, DateTime at, int salt) =>
        new(GuidFrom(salt), null, ticketId, null, Guid.NewGuid(), at, null);

    private static Guid GuidFrom(int salt)
    {
        var bytes = new byte[16];
        bytes[0] = (byte)salt;
        return new Guid(bytes);
    }
}
