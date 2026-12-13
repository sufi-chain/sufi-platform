using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketBoardAppService : SufiApplicationService, ITicketBoardAppService
{
    private readonly ITicketBoardRepository _boards;
    private readonly ITicketWorkflowRepository _workflows;

    public TicketBoardAppService(ITicketBoardRepository boards, ITicketWorkflowRepository workflows)
    {
        _boards = boards;
        _workflows = workflows;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<List<TicketBoardDto>> GetListAsync(Guid projectId)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        scope.Ensure(projectId);
        var boards = await _boards.GetListAsync(projectId, scope.RestrictToProjectIds);
        return boards.Select(Map).ToList();
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketBoardDto> GetAsync(Guid id)
    {
        var board = await _boards.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        return Map(board);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardDto> CreateAsync(SaveTicketBoardInput input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var board = new TicketBoard(GuidGenerator.Create(), CurrentTenant.Id, input.ProjectId, input.Name, input.IsDefault, input.Query, input.Kind);
        ApplyColumns(board, input.Columns);
        await ClearOtherDefaultsAsync(board);
        await _boards.InsertAsync(board, autoSave: true);
        return Map(board);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardDto> UpdateAsync(Guid id, SaveTicketBoardInput input)
    {
        var board = await _boards.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        board.Rename(input.Name);
        board.SetQuery(input.Query);
        board.SetDefault(input.IsDefault);
        board.SetKind(input.Kind);
        ApplyColumns(board, input.Columns);
        await ClearOtherDefaultsAsync(board);
        await _boards.UpdateAsync(board, autoSave: true);
        return Map(board);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task<TicketBoardDto> SaveQueryAsync(Guid id, SaveTicketBoardQueryInput input)
    {
        var board = await _boards.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        board.SetQuery(input?.Query);
        await _boards.UpdateAsync(board, autoSave: true);
        return Map(board);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var board = await _boards.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, board.ProjectId);
        await _boards.DeleteAsync(board);
    }

    [Authorize(TicketingPermissions.ManageBoards)]
    [Authorize(HelpDeskPermissions.Projects.Default)]
    public virtual async Task<TicketBoardDto> CopyToProjectAsync(Guid id, CopyTicketBoardInput input)
    {
        if (input.TargetProjectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.ProjectRequired);
        }

        var source = await _boards.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, source.ProjectId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.TargetProjectId);
        var statusIds = source.Columns.Select(column => column.WorkflowStatusId).ToList();
        var sourceStatuses = await _workflows.GetStatusesByIdsAsync(statusIds);
        var keys = sourceStatuses.ToDictionary(status => status.Id, status => status.Key);
        var target = await _workflows.FindDefaultForProjectAsync(input.TargetProjectId);
        var targetIds = target == null
            ? new Dictionary<string, Guid>(StringComparer.Ordinal)
            : target.Statuses.ToDictionary(status => status.Key, status => status.Id, StringComparer.Ordinal);
        var columns = TicketBoardProjectCopy.MapColumns(
            source.Columns.Select(column => new TicketBoardColumnCopySource(
                keys.TryGetValue(column.WorkflowStatusId, out var key) ? key : string.Empty,
                column.SortOrder,
                column.WipLimit,
                column.WipMode)),
            targetIds,
            GuidGenerator.Create);
        var copy = new TicketBoard(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.TargetProjectId,
            source.Name,
            isDefault: false,
            source.Query,
            source.Kind);
        if (columns.Count > 0)
        {
            copy.SyncColumns(columns);
        }

        await _boards.InsertAsync(copy, autoSave: true);
        return Map(copy);
    }

    protected virtual void ApplyColumns(TicketBoard board, IEnumerable<SaveTicketBoardColumnInput> columns)
    {
        board.SyncColumns(columns.Select(column => new TicketBoardColumnChange(
            column.Id ?? GuidGenerator.Create(),
            column.WorkflowStatusId,
            column.SortOrder,
            column.WipLimit,
            column.WipMode,
            column.Name)).ToList());
    }

    protected virtual async Task ClearOtherDefaultsAsync(TicketBoard board)
    {
        if (!board.IsDefault)
        {
            return;
        }

        var others = await _boards.GetListAsync(board.ProjectId, restrictToProjectIds: null);
        foreach (var other in others.Where(item => item.Id != board.Id && item.IsDefault))
        {
            other.SetDefault(false);
            await _boards.UpdateAsync(other, autoSave: true);
        }
    }

    protected virtual TicketBoardDto Map(TicketBoard board) => new()
    {
        Id = board.Id,
        ProjectId = board.ProjectId,
        Name = board.Name,
        Query = board.Query,
        IsDefault = board.IsDefault,
        Kind = board.Kind,
        Columns = board.Columns
            .OrderBy(column => column.SortOrder)
            .Select(column => new TicketBoardColumnDto
            {
                Id = column.Id,
                WorkflowStatusId = column.WorkflowStatusId,
                Name = column.Name,
                SortOrder = column.SortOrder,
                WipLimit = column.WipLimit,
                WipMode = column.WipMode
            })
            .ToList()
    };
}
