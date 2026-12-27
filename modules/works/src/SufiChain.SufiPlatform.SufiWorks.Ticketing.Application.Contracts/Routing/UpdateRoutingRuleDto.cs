using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class UpdateRoutingRuleDto
{
    [Required]
    [StringLength(TicketingConsts.MaxRoutingRuleNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public Guid OrganizationUnitId { get; set; }

    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? RequiredRoleId { get; set; }
    public int Order { get; set; }
    public bool IsActive { get; set; } = true;
}
