using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Records.Dtos;

/// <summary>
/// Full form record DTO including the raw <c>Values</c> as a dictionary.
/// </summary>
public class FormRecordDto : FullAuditedEntityDto<Guid>
{
    public Guid FormDefinitionId { get; set; }
    public string FormKey { get; set; } = null!;
    public int SchemaVersion { get; set; }

    /// <summary>Field payload; key = FormField.Name, value = typed payload.</summary>
    public Dictionary<string, object?> Values { get; set; } = new();

    /// <summary>Lookup names for human-readable MCP responses. Keep Values IDs for filters and writes.</summary>
    public Dictionary<string, List<FormRecordLookupDisplayValueDto>> LookupDisplayValues { get; set; } = new();

    public string? SourceModule { get; set; }
    public string? ExternalReference { get; set; }
    public Guid? WorkflowInstanceId { get; set; }

    /// <summary>Chat session this submission was filled from. Null when it was not filled in a chat.</summary>
    public Guid? ChatSessionId { get; set; }
}

public class FormRecordLookupDisplayValueDto
{
    public Guid Id { get; set; }

    /// <summary>Null when the referenced item is missing or not readable; never infer a name from its ID.</summary>
    public string? DisplayName { get; set; }
}
