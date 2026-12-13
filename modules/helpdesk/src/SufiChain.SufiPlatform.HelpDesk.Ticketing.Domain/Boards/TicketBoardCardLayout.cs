using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Which fields a board shows on its cards, and in which order.
/// Keyed by board id so it can be stored before the board aggregate exists.
/// </summary>
public class TicketBoardCardLayout : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const string DefaultDisplayName = "Board cards";

    public Guid? TenantId { get; protected set; }

    public Guid BoardId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string DisplayName { get; protected set; } = string.Empty;

    public TicketBoardCardLayoutMode Mode { get; protected set; } = TicketBoardCardLayoutMode.Detailed;

    public virtual ICollection<TicketBoardCardField> Fields { get; protected set; } = new List<TicketBoardCardField>();

    protected TicketBoardCardLayout()
    {
    }

    public TicketBoardCardLayout(
        Guid id,
        Guid? tenantId,
        Guid boardId,
        Guid projectId,
        string displayName,
        TicketBoardCardLayoutMode mode)
        : base(id)
    {
        if (boardId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.CardLayoutNotFound).WithData("BoardId", boardId);
        }

        if (projectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.CardLayoutProjectRequired);
        }

        TenantId = tenantId;
        BoardId = boardId;
        ProjectId = projectId;
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), TicketingConsts.MaxCardLayoutNameLength);
        Mode = mode;
    }

    public static TicketBoardCardLayout CreateDefault(
        Guid id,
        Guid? tenantId,
        Guid boardId,
        Guid projectId,
        string? displayName,
        Func<Guid> nextId,
        TicketBoardCardLayoutMode mode = TicketBoardCardLayoutMode.Detailed)
    {
        var layout = new TicketBoardCardLayout(
            id,
            tenantId,
            boardId,
            projectId,
            string.IsNullOrWhiteSpace(displayName) ? DefaultDisplayName : displayName,
            mode);
        var specs = new List<TicketBoardCardFieldSpec>(TicketBoardCardFieldKeys.DefaultOrder.Length);
        for (var index = 0; index < TicketBoardCardFieldKeys.DefaultOrder.Length; index++)
        {
            specs.Add(new TicketBoardCardFieldSpec(
                TicketBoardCardFieldKeys.DefaultOrder[index],
                TicketBoardCardFieldSource.Standard,
                index,
                isVisible: true));
        }

        layout.ReplaceFields(specs, nextId);
        return layout;
    }

    public virtual void Rename(string displayName) =>
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), TicketingConsts.MaxCardLayoutNameLength);

    public virtual void SetMode(TicketBoardCardLayoutMode mode) => Mode = mode;

    public virtual void ReplaceFields(IReadOnlyList<TicketBoardCardFieldSpec> specs, Func<Guid> nextId)
    {
        if (specs == null || specs.Count == 0)
        {
            throw new BusinessException(TicketingErrorCodes.CardFieldKeyRequired);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ordered = specs.OrderBy(spec => spec.SortOrder).ToList();
        var index = 0;
        foreach (var spec in ordered)
        {
            var key = Check.NotNullOrWhiteSpace(spec.FieldKey, nameof(spec.FieldKey), TicketingConsts.MaxCardFieldKeyLength).Trim();
            if (!seen.Add(key))
            {
                throw new BusinessException(TicketingErrorCodes.CardFieldDuplicate).WithData("FieldKey", key);
            }

            if (spec.Source == TicketBoardCardFieldSource.Standard && !TicketBoardCardFieldKeys.IsStandard(key))
            {
                throw new BusinessException(TicketingErrorCodes.CardFieldKeyRequired).WithData("FieldKey", key);
            }

            if (spec.Source == TicketBoardCardFieldSource.Custom && TicketBoardCardFieldKeys.IsStandard(key))
            {
                throw new BusinessException(TicketingErrorCodes.CardFieldDuplicate).WithData("FieldKey", key);
            }

            var existing = Fields.FirstOrDefault(field => string.Equals(field.FieldKey, key, StringComparison.Ordinal));
            if (existing == null)
            {
                Fields.Add(new TicketBoardCardField(nextId(), TenantId, Id, key, spec.Source, index, spec.IsVisible));
            }
            else
            {
                existing.Retarget(spec.Source, index, spec.IsVisible);
            }

            index++;
        }

        var removed = Fields.Where(field => !seen.Contains(field.FieldKey)).ToList();
        foreach (var field in removed)
        {
            Fields.Remove(field);
        }
    }

    public virtual IReadOnlyList<TicketBoardCardField> VisibleFields() =>
        Fields.Where(field => field.IsVisible).OrderBy(field => field.SortOrder).ToList();
}
