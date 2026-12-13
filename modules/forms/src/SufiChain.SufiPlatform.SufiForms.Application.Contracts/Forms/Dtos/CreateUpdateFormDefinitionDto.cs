using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

/// <summary>
/// Input DTO for creating or updating a <c>FormDefinition</c>.
/// </summary>
public class CreateUpdateFormDefinitionDto
{
    [Required]
    [MaxLength(SufiFormsConsts.MaxKeyLength)]
    public string Key { get; set; } = null!;

    [Required]
    [MaxLength(SufiFormsConsts.MaxNameLength)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(SufiFormsConsts.MaxDisplayNameLength)]
    public string DisplayName { get; set; } = null!;

    [MaxLength(SufiFormsConsts.MaxDescriptionLength)]
    public string? Description { get; set; }

    [MaxLength(SufiFormsConsts.MaxTagScopeLength)]
    public string? TagScope { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Default off. Published active forms stay private until this is set.</summary>
    public bool AllowAnonymousPublic { get; set; }

    public List<CreateUpdateFormFieldDto> Fields { get; set; } = new();

    public List<CreateUpdateFormPageDto> Pages { get; set; } = new();
}
