using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

/// <summary>
/// Full form definition DTO including its field collection.
/// </summary>
public class FormDefinitionDto : FullAuditedEntityDto<Guid>
{
    public string Key { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string? Description { get; set; }
    public int SchemaVersion { get; set; }
    public FormPublishState PublishState { get; set; }
    public string TagScope { get; set; } = null!;
    public bool IsActive { get; set; }

    /// <summary>When true, a published active form can be read and submitted without a user.</summary>
    public bool AllowAnonymousPublic { get; set; }
    public List<FormFieldDto> Fields { get; set; } = new();

    /// <summary>Empty means the form has no pages.</summary>
    public List<FormPageDto> Pages { get; set; } = new();
}
