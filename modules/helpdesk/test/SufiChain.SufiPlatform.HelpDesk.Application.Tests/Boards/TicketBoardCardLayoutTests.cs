using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Boards;

public class TicketBoardCardLayoutTests
{
    [Fact]
    public void Default_service_workflow_keeps_categories_and_the_service_desk_kind()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);

        workflow.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ServiceDesk);
        workflow.RequireByKey(TicketWorkflowStatusKeys.New).Category.ShouldBe(TicketWorkflowStatusCategory.ToDo);
        workflow.RequireByKey(TicketWorkflowStatusKeys.Assigned).Category.ShouldBe(TicketWorkflowStatusCategory.ToDo);
        workflow.RequireByKey(TicketWorkflowStatusKeys.InProgress).Category.ShouldBe(TicketWorkflowStatusCategory.InProgress);
        workflow.RequireByKey(TicketWorkflowStatusKeys.WaitingCustomer).Category.ShouldBe(TicketWorkflowStatusCategory.InProgress);
        workflow.RequireByKey(TicketWorkflowStatusKeys.WaitingThirdParty).Category.ShouldBe(TicketWorkflowStatusCategory.InProgress);
        workflow.RequireByKey(TicketWorkflowStatusKeys.Resolved).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
        workflow.RequireByKey(TicketWorkflowStatusKeys.Closed).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
        workflow.RequireByKey(TicketWorkflowStatusKeys.Cancelled).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
    }

    [Fact]
    public void Scrum_template_has_three_categories_and_four_transitions()
    {
        var workflow = ScrumKanbanWorkflowFactory.Create(null, Guid.NewGuid);

        workflow.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ScrumKanban);
        workflow.IsDefault.ShouldBeFalse();
        workflow.ProjectId.ShouldBeNull();
        workflow.Statuses.Count.ShouldBe(3);
        workflow.RequireByKey(TicketWorkflowStatusKeys.ToDo).Category.ShouldBe(TicketWorkflowStatusCategory.ToDo);
        workflow.RequireByKey(TicketWorkflowStatusKeys.InProgress).Category.ShouldBe(TicketWorkflowStatusCategory.InProgress);
        workflow.RequireByKey(TicketWorkflowStatusKeys.Done).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
        workflow.Transitions.Count.ShouldBe(4);
        workflow.Transitions.Select(item => item.Name).OrderBy(name => name).ShouldBe(new[] { "Complete", "Reopen", "Return", "Start" });
    }

    [Fact]
    public void Copy_for_a_project_remaps_ids_and_keeps_categories()
    {
        var source = ScrumKanbanWorkflowFactory.Create(null, Guid.NewGuid);
        var projectId = Guid.NewGuid();

        var copy = TicketWorkflowProjectSeeder.CopyForProject(source, null, projectId, Guid.NewGuid);

        copy.Id.ShouldNotBe(source.Id);
        copy.ProjectId.ShouldBe(projectId);
        copy.IsDefault.ShouldBeTrue();
        copy.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ScrumKanban);
        copy.Statuses.Select(status => status.Id).Intersect(source.Statuses.Select(status => status.Id)).ShouldBeEmpty();
        copy.RequireByKey(TicketWorkflowStatusKeys.Done).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
        copy.Transitions.ShouldAllBe(transition =>
            copy.Statuses.Any(status => status.Id == transition.FromStatusId) &&
            copy.Statuses.Any(status => status.Id == transition.ToStatusId));
    }

    [Fact]
    public void Backfill_repairs_a_known_status_and_marks_the_tenant_default()
    {
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, TicketWorkflow.DefaultName, null, true);
        workflow.AddStatus(new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, TicketWorkflowStatusKeys.InProgress, 0, "#000000",
            true, false, false, false, false, true, null));

        var changed = TicketWorkflowCategoryBackfill.Apply(workflow);

        changed.ShouldBeTrue();
        workflow.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ServiceDesk);
        workflow.Statuses.Single().Category.ShouldBe(TicketWorkflowStatusCategory.InProgress);
        TicketWorkflowCategoryBackfill.Apply(workflow).ShouldBeFalse();
    }

    [Fact]
    public async Task Provisioner_copies_the_tenant_template_once()
    {
        var projectId = Guid.NewGuid();
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        TicketWorkflow? stored = null;
        var inserts = 0;
        workflows.FindDefaultForProjectAsync(projectId, Arg.Any<CancellationToken>()).Returns(_ => stored);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>())
            .Returns(DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                inserts++;
                return call.Arg<TicketWorkflow>();
            });

        var created = await TicketWorkflowProjectProvisioner.EnsureDefaultAsync(workflows, null, projectId, Guid.NewGuid);
        stored = created;
        var again = await TicketWorkflowProjectProvisioner.EnsureDefaultAsync(workflows, null, projectId, Guid.NewGuid);

        inserts.ShouldBe(1);
        created.ProjectId.ShouldBe(projectId);
        created.IsDefault.ShouldBeTrue();
        created.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ServiceDesk);
        again.Id.ShouldBe(created.Id);
    }

    [Fact]
    public void Default_card_layout_shows_the_standard_fields_in_order()
    {
        var layout = TicketBoardCardLayout.CreateDefault(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid);

        layout.DisplayName.ShouldBe(TicketBoardCardLayout.DefaultDisplayName);
        layout.Mode.ShouldBe(TicketBoardCardLayoutMode.Detailed);
        layout.VisibleFields().Select(field => field.FieldKey).ShouldBe(TicketBoardCardFieldKeys.DefaultOrder);
    }

    [Fact]
    public void Replace_fields_hides_one_field_reorders_and_accepts_a_custom_key()
    {
        var layout = TicketBoardCardLayout.CreateDefault(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "Cards", Guid.NewGuid);
        var specs = TicketBoardCardFieldKeys.DefaultOrder
            .Select((key, index) => new TicketBoardCardFieldSpec(
                key,
                TicketBoardCardFieldSource.Standard,
                key == TicketBoardCardFieldKeys.Title ? 0 : index + 1,
                key != TicketBoardCardFieldKeys.SlaTimer))
            .Append(new TicketBoardCardFieldSpec("customerTier", TicketBoardCardFieldSource.Custom, 20, true))
            .ToList();

        layout.ReplaceFields(specs, Guid.NewGuid);

        var visible = layout.VisibleFields();
        visible[0].FieldKey.ShouldBe(TicketBoardCardFieldKeys.Title);
        visible.ShouldNotContain(field => field.FieldKey == TicketBoardCardFieldKeys.SlaTimer);
        visible.ShouldContain(field => field.FieldKey == "customerTier" && field.Source == TicketBoardCardFieldSource.Custom);
    }

    [Fact]
    public void Duplicate_or_blank_field_keys_are_rejected()
    {
        var layout = TicketBoardCardLayout.CreateDefault(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "Cards", Guid.NewGuid);
        var duplicate = new[]
        {
            new TicketBoardCardFieldSpec(TicketBoardCardFieldKeys.Key, TicketBoardCardFieldSource.Standard, 0, true),
            new TicketBoardCardFieldSpec(TicketBoardCardFieldKeys.Key, TicketBoardCardFieldSource.Standard, 1, true)
        };
        Should.Throw<BusinessException>(() => layout.ReplaceFields(duplicate, Guid.NewGuid))
            .Code.ShouldBe(TicketingErrorCodes.CardFieldDuplicate);

        var unknown = new[] { new TicketBoardCardFieldSpec("not-a-standard-field", TicketBoardCardFieldSource.Standard, 0, true) };
        Should.Throw<BusinessException>(() => layout.ReplaceFields(unknown, Guid.NewGuid))
            .Code.ShouldBe(TicketingErrorCodes.CardFieldKeyRequired);
        Should.Throw<ArgumentException>(() => layout.ReplaceFields(
            new[] { new TicketBoardCardFieldSpec("  ", TicketBoardCardFieldSource.Custom, 0, true) },
            Guid.NewGuid));
    }

    [Fact]
    public void Card_mapper_uses_the_ticket_estimate_and_leaves_board_owned_fields_empty()
    {
        var ticket = new Ticket(
            Guid.NewGuid(),
            "HD-1042",
            "Sample",
            "Body",
            TicketPriority.High,
            Guid.NewGuid(),
            "qa@offline.test",
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        var due = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        ticket.SetDueDate(due);
        ticket.SetPlanningEstimate(5m, null);
        ticket.SetRemainingEstimateMinutes(90);

        var card = TicketBoardCardMapper.FromTicket(ticket, new Dictionary<string, string?> { ["customerTier"] = "gold" });

        card.Key.ShouldBe("HD-1042");
        card.Title.ShouldBe("Sample");
        card.Priority.ShouldBe(TicketPriority.High);
        card.RemainingEstimateMinutes.ShouldBe(90);
        card.SlaStatus.ShouldBe(ticket.SlaStatus);
        card.DueDate.ShouldBe(due);
        card.EstimatePoints.ShouldBe(5m);
        card.Labels.ShouldBeEmpty();
        card.TypeIcon.ShouldBeNull();
        card.CustomFields["customerTier"].ShouldBe("gold");
    }
}
