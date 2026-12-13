using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiForms.Records.Dtos;

/// <summary>
/// Input DTO for creating or updating a form record.
/// Values dictionary keys must match FormField.Name of the target form.
/// </summary>
public class CreateUpdateFormRecordDto
{
    /// <summary>Field payload: key = FormField.Name, value = typed value.</summary>
    [Required]
    public Dictionary<string, object?> Values { get; set; } = new();

    [MaxLength(SufiFormsConsts.MaxSourceModuleLength)]
    public string? SourceModule { get; set; }

    [MaxLength(SufiFormsConsts.MaxExternalReferenceLength)]
    public string? ExternalReference { get; set; }

    public Guid? WorkflowInstanceId { get; set; }

    /// <summary>Chat session this submission was filled from. Omit it for a submission outside chat.</summary>
    public Guid? ChatSessionId { get; set; }
}
