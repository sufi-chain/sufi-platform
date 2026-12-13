using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiForms.Etos;

/// <summary>
/// Published when a <c>FormDefinition</c> is transitioned to <c>Published</c> state.
/// Consumers should invalidate schema caches keyed by <see cref="FormKey"/>.
/// </summary>
[EventName("SufiForms.FormDefinition.Published")]
public class FormDefinitionPublishedEto
{
    /// <summary>The <c>FormDefinition</c> primary key.</summary>
    public Guid FormDefinitionId { get; set; }

    /// <summary>Stable form key (e.g. <c>ticket-intake</c>).</summary>
    public string FormKey { get; set; } = null!;

    /// <summary>New schema version after publish.</summary>
    public int SchemaVersion { get; set; }

    /// <summary>Tenant that owns this form, or <c>null</c> for host forms.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>UTC timestamp of the publish action.</summary>
    public DateTime OccurredAt { get; set; }
}
