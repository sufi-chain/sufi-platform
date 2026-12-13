using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using Volo.Abp;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public abstract class TicketBoardCardLayoutPersistenceTests<TModule> : AbpIntegratedTest<TModule>
    where TModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task Layout_fields_and_workflow_category_round_trip()
    {
        var tenantId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var layoutId = Guid.NewGuid();
        var workflowId = Guid.NewGuid();

        await InTenant(tenantId, async () =>
        {
            var layout = TicketBoardCardLayout.CreateDefault(layoutId, tenantId, boardId, projectId, "Board cards", Guid.NewGuid);
            layout.SetMode(TicketBoardCardLayoutMode.Compact);
            var specs = TicketBoardCardFieldKeys.DefaultOrder
                .Select((key, index) => new TicketBoardCardFieldSpec(
                    key,
                    TicketBoardCardFieldSource.Standard,
                    index,
                    key != TicketBoardCardFieldKeys.Labels))
                .Append(new TicketBoardCardFieldSpec("customerTier", TicketBoardCardFieldSource.Custom, 9, true))
                .ToList();
            layout.ReplaceFields(specs, Guid.NewGuid);
            await GetRequiredService<ITicketBoardCardLayoutRepository>().InsertAsync(layout, autoSave: true);

            var workflow = ScrumKanbanWorkflowFactory.Create(tenantId, Guid.NewGuid);
            workflowId = workflow.Id;
            await GetRequiredService<ITicketWorkflowRepository>().InsertAsync(workflow, autoSave: true);
        });

        await InTenant(tenantId, async () =>
        {
            var layout = await GetRequiredService<ITicketBoardCardLayoutRepository>().FindWithFieldsAsync(layoutId);
            layout.ShouldNotBeNull();
            layout!.BoardId.ShouldBe(boardId);
            layout.ProjectId.ShouldBe(projectId);
            layout.Mode.ShouldBe(TicketBoardCardLayoutMode.Compact);
            layout.Fields.Single(field => field.FieldKey == TicketBoardCardFieldKeys.Labels).IsVisible.ShouldBeFalse();
            layout.Fields.ShouldContain(field =>
                field.FieldKey == "customerTier" && field.Source == TicketBoardCardFieldSource.Custom && field.IsVisible);

            var workflow = (await GetRequiredService<ITicketWorkflowRepository>().GetListWithDetailsAsync())
                .Single(item => item.Id == workflowId);
            workflow.TemplateKind.ShouldBe(TicketWorkflowTemplateKind.ScrumKanban);
            workflow.RequireByKey(TicketWorkflowStatusKeys.Done).Category.ShouldBe(TicketWorkflowStatusCategory.Done);
            workflow.RequireByKey(TicketWorkflowStatusKeys.ToDo).Category.ShouldBe(TicketWorkflowStatusCategory.ToDo);
        });
    }

    private async Task InTenant(Guid? tenantId, Func<Task> action)
    {
        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: false);
            await action();
            await unitOfWork.CompleteAsync();
        }
    }
}
