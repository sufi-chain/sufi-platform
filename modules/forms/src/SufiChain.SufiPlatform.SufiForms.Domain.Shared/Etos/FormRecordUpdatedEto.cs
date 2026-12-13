using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiForms.Etos;

/// <summary>
/// Published when an existing <c>FormRecord</c> values are updated.
/// </summary>
[EventName("SufiForms.FormRecord.Updated")]
public class FormRecordUpdatedEto
{
    public Guid FormRecordId { get; set; }
    public Guid FormDefinitionId { get; set; }
    public string FormKey { get; set; } = null!;
    public int SchemaVersion { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? LastModifierId { get; set; }
    public DateTime OccurredAt { get; set; }
}
