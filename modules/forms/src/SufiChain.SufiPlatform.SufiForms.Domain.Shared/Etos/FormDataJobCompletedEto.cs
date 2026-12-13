using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiForms.Etos;

/// <summary>
/// Published when a <c>FormDataJob</c> reaches a terminal status (Succeeded or Failed).
/// </summary>
[EventName("SufiForms.FormDataJob.Completed")]
public class FormDataJobCompletedEto
{
    public Guid FormDataJobId { get; set; }
    public Guid FormDefinitionId { get; set; }
    public string FormKey { get; set; } = null!;
    public FormDataJobType JobType { get; set; }
    public FormDataJobStatus Status { get; set; }
    public Guid? TenantId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public int ProcessedCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public Guid? ResultFileItemId { get; set; }
    public DateTime OccurredAt { get; set; }
}
