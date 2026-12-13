using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

/// <summary>
/// Lightweight DTO used in list queries (no fields collection).
/// </summary>
public class FormDefinitionListItemDto : AuditedEntityDto<Guid>
{
    public string Key { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int SchemaVersion { get; set; }
    public FormPublishState PublishState { get; set; }
    public bool IsActive { get; set; }
    public int FieldCount { get; set; }
}
