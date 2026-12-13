using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoard : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const string DefaultName = "Default board";

    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    /// <summary>Saved quick filter, stored as JQL. The board page applies it together with the quick filters.</summary>
    public string? Query { get; protected set; }

    public bool IsDefault { get; protected set; }

    public TicketBoardKind Kind { get; protected set; }

    public virtual ICollection<TicketBoardColumn> Columns { get; protected set; } = new List<TicketBoardColumn>();

    protected TicketBoard()
    {
    }

    public TicketBoard(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string name,
        bool isDefault,
        string? query = null,
        TicketBoardKind kind = TicketBoardKind.Kanban)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        Rename(name);
        IsDefault = isDefault;
        SetQuery(query);
        SetKind(kind);
    }

    public virtual void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkflowNameLength);

    public virtual void SetQuery(string? query)
    {
        Query = string.IsNullOrWhiteSpace(query)
            ? null
            : Check.Length(query.Trim(), nameof(query), TicketingConsts.MaxBoardQueryLength);
    }

    public virtual void SetDefault(bool isDefault) => IsDefault = isDefault;

    public virtual void SetKind(TicketBoardKind kind) => Kind = kind;

    public virtual TicketBoardColumn AddColumn(
        Guid id,
        Guid workflowStatusId,
        int sortOrder,
        int? wipLimit,
        TicketBoardWipMode wipMode = TicketBoardWipMode.Warn,
        string? name = null)
    {
        if (Columns.Any(column => column.WorkflowStatusId == workflowStatusId))
        {
            throw new BusinessException(TicketingErrorCodes.BoardColumnDuplicate)
                .WithData("WorkflowStatusId", workflowStatusId);
        }

        var column = new TicketBoardColumn(id, TenantId, Id, workflowStatusId, sortOrder, wipLimit, wipMode);
        column.SetName(name);
        Columns.Add(column);
        return column;
    }

    public virtual void RemoveColumn(Guid columnId)
    {
        var column = Columns.FirstOrDefault(item => item.Id == columnId)
            ?? throw new BusinessException(TicketingErrorCodes.BoardColumnNotFound).WithData("ColumnId", columnId);
        Columns.Remove(column);
    }

    public virtual void SyncColumns(IReadOnlyCollection<TicketBoardColumnChange> columns)
    {
        var incoming = columns.ToList();
        if (incoming.Select(column => column.WorkflowStatusId).Distinct().Count() != incoming.Count)
        {
            throw new BusinessException(TicketingErrorCodes.BoardColumnDuplicate);
        }

        var incomingIds = incoming.Select(column => column.Id).ToHashSet();
        foreach (var existing in Columns.Where(column => !incomingIds.Contains(column.Id)).ToList())
        {
            Columns.Remove(existing);
        }

        foreach (var change in incoming)
        {
            var existing = Columns.FirstOrDefault(column => column.Id == change.Id);
            if (existing == null)
            {
                AddColumn(change.Id, change.WorkflowStatusId, change.SortOrder, change.WipLimit, change.WipMode, change.Name);
                continue;
            }

            if (existing.WorkflowStatusId != change.WorkflowStatusId)
            {
                Columns.Remove(existing);
                AddColumn(change.Id, change.WorkflowStatusId, change.SortOrder, change.WipLimit, change.WipMode, change.Name);
                continue;
            }

            existing.Reorder(change.SortOrder);
            existing.SetWip(change.WipLimit, change.WipMode);
            existing.SetName(change.Name);
        }
    }
}

public readonly record struct TicketBoardColumnChange(
    Guid Id,
    Guid WorkflowStatusId,
    int SortOrder,
    int? WipLimit,
    TicketBoardWipMode WipMode = TicketBoardWipMode.Warn,
    string? Name = null);
