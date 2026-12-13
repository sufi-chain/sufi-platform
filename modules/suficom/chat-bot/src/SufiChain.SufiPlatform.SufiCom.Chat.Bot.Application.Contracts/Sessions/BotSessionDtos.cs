using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;

public class BotSessionStateDto : FullAuditedEntityDto<Guid>
{
    public Guid ChatSessionId { get; set; }

    public Guid BotDefinitionId { get; set; }

    public Guid FlowId { get; set; }

    public int FlowVersion { get; set; }

    public string? CurrentStepKey { get; set; }

    public int CurrentStepIndex { get; set; }

    public BotSessionStatus Status { get; set; }

    public BotChannelType ChannelType { get; set; }

    public List<BotSessionPathStepDto> Path { get; set; } = new();

    public List<BotSessionAnswerDto> Answers { get; set; } = new();
}

public class BotSessionPathStepDto : EntityDto<Guid>
{
    public int Sequence { get; set; }

    public string StepKey { get; set; } = string.Empty;

    public DateTime EnteredAt { get; set; }

    public DateTime? LeftAt { get; set; }

    public BotPathStepOutcome Outcome { get; set; }
}

public class BotSessionAnswerDto : EntityDto<Guid>
{
    public int Sequence { get; set; }

    public string StepKey { get; set; } = string.Empty;

    public Guid? QuestionMessageId { get; set; }

    public string? AnswerText { get; set; }

    public string? SelectedOptionValue { get; set; }

    public bool IsCustomAnswer { get; set; }

    public DateTime AnsweredAt { get; set; }
}

public class StartBotSessionInput
{
    [Required]
    public Guid ChatSessionId { get; set; }

    [Required]
    public Guid BotDefinitionId { get; set; }

    public BotChannelType ChannelType { get; set; }

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? EntryStepKey { get; set; }
}

public class RecordBotStepAnswerInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string StepKey { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxAnswerLength)]
    public string? AnswerText { get; set; }

    [StringLength(ChatBotConsts.MaxOptionValueLength)]
    public string? SelectedOptionValue { get; set; }

    public bool IsCustomAnswer { get; set; }

    public Guid? QuestionMessageId { get; set; }
}
