using System.ComponentModel.DataAnnotations;

using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

using Volo.Abp.Application.Services;



namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;



public interface IFormCreatorAppService : IApplicationService

{

    Task<Guid> CreateComposerSessionAsync();

    Task<List<FormCreatorMessageDto>> GetComposerTranscriptAsync(Guid sessionId);

    Task<FormCreatorReplyDto> ConverseAsync(FormCreatorConversationInput input);

    Task<FormDefinitionDto> BuildAsync(FormCreatorBuildInput input);

}



public class FormCreatorMessageDto

{

    public bool IsAssistant { get; set; }

    [Required, MaxLength(32000)] public string Content { get; set; } = string.Empty;

    [MaxLength(10)] public List<Guid> AttachmentFileIds { get; set; } = new();

}



public class FormCreatorConversationInput

{

    public Guid? ProgressTurnId { get; set; }



    [MaxLength(8000)] public string Message { get; set; } = string.Empty;

    [MaxLength(32000)] public string? Proposal { get; set; }

    [Required] public List<FormCreatorMessageDto> History { get; set; } = new();

    public Guid? DefinitionId { get; set; }

    public bool PrepareProposal { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public Guid? SessionId { get; set; }

    [MaxLength(10)] public List<Guid> AttachmentFileIds { get; set; } = new();

}



public class FormCreatorReplyDto

{

    public string Message { get; set; } = string.Empty;

    public string? Proposal { get; set; }

    public List<string> Missing { get; set; } = new();

}



public class FormCreatorBuildInput

{

    public Guid? ProgressTurnId { get; set; }



    [Required, MaxLength(32000)] public string Proposal { get; set; } = string.Empty;

    public bool Confirmed { get; set; }

    public Guid? ModelConfigurationId { get; set; }

    public Guid? DefinitionId { get; set; }

}

