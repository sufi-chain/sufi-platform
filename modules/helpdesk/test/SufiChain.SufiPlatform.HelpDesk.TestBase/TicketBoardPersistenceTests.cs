using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public abstract class TicketBoardPersistenceTests<TModule> : AbpIntegratedTest<TModule>
    where TModule : IAbpModule
{
    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task A_project_stores_several_boards_and_a_query_hides_the_other_project()
    {
        var tenantId = Guid.NewGuid();
        var projectA = Guid.NewGuid();
        var projectB = Guid.NewGuid();
        var status = Guid.NewGuid();
        await InTenant(tenantId, async () =>
        {
            var boards = GetRequiredService<ITicketBoardRepository>();
            var service = Board(tenantId, projectA, "Service", isDefault: true, "assignee = me");
            service.SetKind(TicketBoardKind.Scrum);
            service.AddColumn(Guid.NewGuid(), status, 0, 2);
            await boards.InsertAsync(service, autoSave: true);
            await boards.InsertAsync(Board(tenantId, projectA, "Backlog", isDefault: false), autoSave: true);
            await boards.InsertAsync(Board(tenantId, projectB, "Other", isDefault: true), autoSave: true);
        });

        await InTenant(tenantId, async () =>
        {
            var boards = GetRequiredService<ITicketBoardRepository>();
            var visible = await boards.GetListAsync(projectId: null, restrictToProjectIds: [projectA]);
            visible.Select(board => board.Name).ShouldBe(["Backlog", "Service"]);
            visible.Single(board => board.IsDefault).Query.ShouldBe("assignee = me");
            visible.Single(board => board.IsDefault).Kind.ShouldBe(TicketBoardKind.Scrum);
            visible.Single(board => board.Name == "Backlog").Kind.ShouldBe(TicketBoardKind.Kanban);
            visible.Single(board => board.IsDefault).Columns.Single().WorkflowStatusId.ShouldBe(status);
            visible.Single(board => board.IsDefault).Columns.Single().WipLimit.ShouldBe(2);
            (await boards.GetListAsync(projectA, restrictToProjectIds: [])).ShouldBeEmpty();
        });

        await InTenant(Guid.NewGuid(), async () =>
        {
            var boards = await GetRequiredService<ITicketBoardRepository>().GetListAsync(projectId: null, restrictToProjectIds: null);
            boards.ShouldBeEmpty();
        });
    }

    [Fact]
    public async Task A_second_default_board_for_the_same_project_is_rejected()
    {
        var tenantId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        await InTenant(tenantId, async () =>
            await GetRequiredService<ITicketBoardRepository>().InsertAsync(
                Board(tenantId, projectId, "Service", isDefault: true), autoSave: true));

        await Should.ThrowAsync<Exception>(() => InTenant(tenantId, async () =>
            await GetRequiredService<ITicketBoardRepository>().InsertAsync(
                Board(tenantId, projectId, "Also default", isDefault: true), autoSave: true)));

        await InTenant(tenantId, async () =>
        {
            var boards = await GetRequiredService<ITicketBoardRepository>().GetListAsync(projectId, restrictToProjectIds: null);
            boards.Count(board => board.IsDefault).ShouldBe(1);
        });
    }

    private static TicketBoard Board(Guid? tenantId, Guid projectId, string name, bool isDefault, string? query = null) =>
        new(Guid.NewGuid(), tenantId, projectId, name, isDefault, query);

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
