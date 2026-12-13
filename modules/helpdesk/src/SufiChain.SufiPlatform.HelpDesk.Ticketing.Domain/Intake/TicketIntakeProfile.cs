using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Per-project intake switches. No row, or every switch off, keeps today's ticket flow.
/// </summary>
public class TicketIntakeProfile : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public bool OuStepEnabled { get; protected set; }

    public bool CategoryStepEnabled { get; protected set; }

    public bool FormStepEnabled { get; protected set; }

    public TicketIntakeOuMode OuMode { get; protected set; } = TicketIntakeOuMode.Selection;

    public Guid? OuRootId { get; protected set; }

    /// <summary>Comma-separated organization unit ids when <see cref="OuMode"/> is selection.</summary>
    public string SelectedOrganizationUnitIds { get; protected set; } = string.Empty;

    protected TicketIntakeProfile()
    {
    }

    public TicketIntakeProfile(Guid id, Guid projectId, Guid? tenantId)
        : base(id)
    {
        ProjectId = projectId;
        TenantId = tenantId;
    }

    public virtual void SetSteps(bool ouStepEnabled, bool categoryStepEnabled, bool formStepEnabled)
    {
        OuStepEnabled = ouStepEnabled;
        CategoryStepEnabled = categoryStepEnabled;
        FormStepEnabled = formStepEnabled;
    }

    public virtual void SetOrganizationUnits(TicketIntakeOuMode mode, Guid? rootId, IEnumerable<Guid>? selectedIds)
    {
        OuMode = mode;
        OuRootId = mode == TicketIntakeOuMode.Subtree ? rootId : null;
        var ids = (selectedIds ?? Array.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();
        var stored = string.Join(',', ids);
        if (stored.Length > TicketingConsts.MaxIntakeSelectedOrganizationUnitsLength)
        {
            throw new BusinessException(TicketingErrorCodes.IntakeMisconfigured)
                .WithData("reason", "SelectedOrganizationUnits");
        }

        SelectedOrganizationUnitIds = mode == TicketIntakeOuMode.Selection ? stored : string.Empty;
    }

    public virtual IReadOnlyList<Guid> GetSelectedOrganizationUnitIds()
    {
        if (string.IsNullOrWhiteSpace(SelectedOrganizationUnitIds))
        {
            return Array.Empty<Guid>();
        }

        var ids = new List<Guid>();
        foreach (var part in SelectedOrganizationUnitIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(part, out var id) && id != Guid.Empty)
            {
                ids.Add(id);
            }
        }

        return ids;
    }
}
