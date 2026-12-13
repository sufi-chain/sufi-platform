using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

/// <summary>
/// DTO for a single <c>FormField</c> within a <see cref="FormDefinitionDto"/>.
/// </summary>
public class FormFieldDto : EntityDto<Guid>
{
    public string Name { get; set; } = null!;
    public FormFieldType FieldType { get; set; }
    public string DisplayName { get; set; } = null!;
    public string? DisplayNameKey { get; set; }
    public bool IsRequired { get; set; }
    public bool IsIndexable { get; set; }
    public int DisplayOrder { get; set; }
    public string? OptionsJson { get; set; }

    /// <summary>Empty means this field has no show/skip/next rules.</summary>
    public List<FormBranchRuleDto> BranchRules { get; set; } = new();
}
