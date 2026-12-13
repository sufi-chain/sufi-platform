using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketWorkflowStatus : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid WorkflowId { get; protected set; }

    public string Key { get; protected set; } = string.Empty;

    public TicketWorkflowLocalizedText Name { get; protected set; } = new();

    public TicketWorkflowLocalizedText PortalLabel { get; protected set; } = new();

    public string Color { get; protected set; } = "#64748b";

    public int SortOrder { get; protected set; }

    public bool IsInitial { get; protected set; }

    public bool IsFinal { get; protected set; }

    public bool IsCancelled { get; protected set; }

    public bool PausesSla { get; protected set; }

    public bool StopsSla { get; protected set; }

    public bool ShowOnPortal { get; protected set; } = true;

    public TicketWorkflowStatusCategory Category { get; protected set; }

    protected TicketWorkflowStatus()
    {
    }

    public TicketWorkflowStatus(
        Guid id,
        Guid? tenantId,
        Guid workflowId,
        string key,
        int sortOrder,
        string color,
        bool isInitial,
        bool isFinal,
        bool isCancelled,
        bool pausesSla,
        bool stopsSla,
        bool showOnPortal,
        string? nameLocalizationKey,
        TicketWorkflowStatusCategory category = TicketWorkflowStatusCategory.ToDo)
        : base(id)
    {
        TenantId = tenantId;
        WorkflowId = workflowId;
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), TicketingConsts.MaxWorkflowStatusKeyLength);
        SortOrder = sortOrder;
        Color = string.IsNullOrWhiteSpace(color) ? "#64748b" : color.Trim();
        IsInitial = isInitial;
        IsFinal = isFinal;
        IsCancelled = isCancelled;
        PausesSla = pausesSla;
        StopsSla = stopsSla;
        ShowOnPortal = showOnPortal;
        Name.LocalizationKey = nameLocalizationKey;
        PortalLabel.LocalizationKey = nameLocalizationKey;
        Category = category;
    }

    public virtual void Rename(TicketWorkflowLocalizedText name, TicketWorkflowLocalizedText portalLabel)
    {
        Name = name ?? new TicketWorkflowLocalizedText();
        PortalLabel = portalLabel ?? new TicketWorkflowLocalizedText();
    }

    public virtual void Recolor(string color) =>
        Color = string.IsNullOrWhiteSpace(color) ? "#64748b" : color.Trim();

    public virtual void Reorder(int sortOrder) => SortOrder = sortOrder;

    public virtual void SetFlags(bool isInitial, bool isFinal, bool isCancelled, bool pausesSla, bool stopsSla, bool showOnPortal)
    {
        IsInitial = isInitial;
        IsFinal = isFinal;
        IsCancelled = isCancelled;
        PausesSla = pausesSla;
        StopsSla = stopsSla;
        ShowOnPortal = showOnPortal;
    }

    public virtual void ClearInitial() => IsInitial = false;

    public virtual void SetCategory(TicketWorkflowStatusCategory category) => Category = category;
}
