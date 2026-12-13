using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

public class CreateUpdateFormFieldDto
{
    public Guid? Id { get; set; }

    [Required]
    [MaxLength(SufiFormsConsts.MaxKeyLength)]
    public string Name { get; set; } = null!;

    public FormFieldType FieldType { get; set; }

    [Required]
    [MaxLength(SufiFormsConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = null!;

    [MaxLength(SufiFormsConsts.MaxKeyLength)]
    public string? DisplayNameKey { get; set; }

    public bool IsRequired { get; set; }
    public bool IsIndexable { get; set; }
    public int DisplayOrder { get; set; }

    [MaxLength(SufiFormsConsts.MaxFieldOptionsJsonLength)]
    public string? OptionsJson { get; set; }

    public List<FormBranchRuleInput> BranchRules { get; set; } = new();

    public static CreateUpdateFormFieldDto From(FormFieldDto field)
    {
        return new CreateUpdateFormFieldDto
        {
            Id = field.Id,
            Name = field.Name,
            FieldType = field.FieldType,
            DisplayName = field.DisplayName,
            DisplayNameKey = field.DisplayNameKey,
            IsRequired = field.IsRequired,
            IsIndexable = field.IsIndexable,
            DisplayOrder = field.DisplayOrder,
            OptionsJson = field.OptionsJson,
            BranchRules = field.BranchRules.Select(FormBranchRuleInput.From).ToList()
        };
    }
}
