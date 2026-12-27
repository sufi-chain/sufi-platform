using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

public class SlaTargetDto
{
    public Guid Id { get; set; }
    public TicketPriority Priority { get; set; }
    public int ResponseMinutes { get; set; }
    public int ResolutionMinutes { get; set; }
}

public class SlaPolicyDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid CalendarId { get; set; }
    public int AtRiskPercent { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public bool IsActive { get; set; }
    public List<SlaTargetDto> Targets { get; set; } = new();
}

public class SlaTargetInputDto
{
    [Required]
    public TicketPriority Priority { get; set; }

    public int ResponseMinutes { get; set; }
    public int ResolutionMinutes { get; set; }
}

public class CreateSlaPolicyDto
{
    [Required]
    [StringLength(TicketingConsts.MaxSlaPolicyNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public Guid CalendarId { get; set; }

    public int AtRiskPercent { get; set; } = 80;
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public List<SlaTargetInputDto> Targets { get; set; } = new();
}

public class UpdateSlaPolicyDto
{
    [Required]
    [StringLength(TicketingConsts.MaxSlaPolicyNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public Guid CalendarId { get; set; }

    public int AtRiskPercent { get; set; } = 80;
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<SlaTargetInputDto> Targets { get; set; } = new();
}

public class GetSlaPoliciesInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// When true, returns only tenant-global policies (<see cref="SlaPolicyDto.ProjectId"/> is null).
    /// Takes precedence over <see cref="ProjectId"/>.
    /// </summary>
    public bool TenantGlobalOnly { get; set; }

    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public bool? IsActive { get; set; }
}
