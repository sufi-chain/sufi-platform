using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

public class FormPageDto : EntityDto<Guid>
{
    public string Key { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public int DisplayOrder { get; set; }

    public List<FormBranchRuleDto> BranchRules { get; set; } = new();
}

public class CreateUpdateFormPageDto
{
    public Guid? Id { get; set; }

    [Required]
    [MaxLength(SufiFormsConsts.MaxKeyLength)]
    public string Key { get; set; } = null!;

    [Required]
    [MaxLength(SufiFormsConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = null!;

    public int DisplayOrder { get; set; }

    public List<FormBranchRuleInput> BranchRules { get; set; } = new();

    public static CreateUpdateFormPageDto From(FormPageDto page)
    {
        return new CreateUpdateFormPageDto
        {
            Id = page.Id,
            Key = page.Key,
            DisplayName = page.DisplayName,
            DisplayOrder = page.DisplayOrder,
            BranchRules = page.BranchRules.Select(FormBranchRuleInput.From).ToList()
        };
    }
}
