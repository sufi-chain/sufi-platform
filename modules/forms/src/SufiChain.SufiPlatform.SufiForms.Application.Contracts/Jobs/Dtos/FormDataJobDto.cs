using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;

public class FormDataJobDto : FullAuditedEntityDto<Guid>
{
    public FormDataJobType JobType { get; set; }
    public Guid FormDefinitionId { get; set; }
    public string FormKey { get; set; } = null!;
    public FormDataJobStatus Status { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string? FilterSnapshot { get; set; }
    public Guid? SourceFileItemId { get; set; }
    public Guid? ResultFileItemId { get; set; }
    public string? ErrorSummary { get; set; }
    public int ProcessedCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
