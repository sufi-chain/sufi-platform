using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiForms.Etos;

/// <summary>
/// Published when a new <c>FormRecord</c> is created.
/// </summary>
[EventName("SufiForms.FormRecord.Created")]
public class FormRecordCreatedEto
{
    public Guid FormRecordId { get; set; }
    public Guid FormDefinitionId { get; set; }
    public string FormKey { get; set; } = null!;
    public int SchemaVersion { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CreatorId { get; set; }
    public string? SourceModule { get; set; }
    public string? ExternalReference { get; set; }
    public Guid? WorkflowInstanceId { get; set; }

    /// <summary>Chat session this submission was filled from, when it was filled in a chat.</summary>
    public Guid? ChatSessionId { get; set; }

    public DateTime OccurredAt { get; set; }
}
