using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;

public interface IFormRecordHooshvareAppService : IApplicationService
{
    Task<Guid> CreateSessionAsync(FormRecordHooshvareSessionInput input);
    Task<FormRecordHooshvareReplyDto> SendAsync(FormRecordHooshvareInput input);
}

public class FormRecordHooshvareSessionInput
{
    [Required, MaxLength(128)] public string HooshvareKey { get; set; } = string.Empty;
    [Required, MaxLength(128)] public string FormKey { get; set; } = string.Empty;
}

public class FormRecordHooshvareMessageDto
{
    public bool IsAssistant { get; set; }
    [Required, MaxLength(32000)] public string Content { get; set; } = string.Empty;
    [Required, MaxLength(10)] public List<Guid> AttachmentFileIds { get; set; } = new();
}

public class FormRecordHooshvareInput : FormRecordHooshvareSessionInput
{
    [Required, MaxLength(8000)] public string Message { get; set; } = string.Empty;
    public Guid? SessionId { get; set; }
    public Guid? ModelConfigurationId { get; set; }
    public string? ReasoningEffort { get; set; }
    public bool? PersistChatSession { get; set; }
    public bool Confirmed { get; set; }
    [MaxLength(128)] public string? RecordId { get; set; }
    [MaxLength(32000)] public string? CurrentValues { get; set; }
    [MaxLength(128)] public string? SchemaVersion { get; set; }
    [Required, MaxLength(10)] public List<Guid> AttachmentFileIds { get; set; } = new();
    [Required, MaxLength(60)] public List<FormRecordHooshvareMessageDto> History { get; set; } = new();
}

public class FormRecordHooshvareReplyDto
{
    public string Message { get; set; } = string.Empty;
    public string WorkspaceName { get; set; } = string.Empty;
    public Guid? SessionId { get; set; }
    public bool PersistedChatSession { get; set; }
}
