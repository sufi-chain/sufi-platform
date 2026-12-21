using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Validation;
using Volo.Abp.Auditing;

namespace SufiChain.SufiPlatform.Tenants;

public class TenantCreateDto : TenantCreateOrUpdateDtoBase
{
    [Required]
    [SufiEmailAddress]
    [MaxLength(256)]
    [Display(Name = "Field:AdminEmailAddress")]
    public virtual string AdminEmailAddress { get; set; }

    [Required]
    [MaxLength(128)]
    [DisableAuditing]
    [Display(Name = "Field:AdminPassword")]
    public virtual string AdminPassword { get; set; }
}
