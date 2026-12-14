using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public class StartPublicBotInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxBindingKeyLength)]
    public string BindingKey { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }

    /// <summary>When set, continue this chat session instead of opening another one.</summary>
    public Guid? ChatSessionId { get; set; }

    public QuestionRunMode Mode { get; set; } = QuestionRunMode.ScriptedFlow;

    public Guid? FormDefinitionId { get; set; }
}

public class PublicBotMessageInput
{
    [Required]
    public Guid BotSessionId { get; set; }

    [Required]
    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string StepKey { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxOptionValueLength)]
    public string? SelectedOptionValue { get; set; }

    [StringLength(ChatBotConsts.MaxAnswerLength)]
    public string? AnswerText { get; set; }

    public bool IsCustomAnswer { get; set; }

    public Guid? QuestionMessageId { get; set; }

    [StringLength(ChatBotConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }
}

public class StartAgentQuestionsInput
{
    [Required]
    public Guid BotDefinitionId { get; set; }

    [StringLength(ChatBotConsts.MaxAnonymousVisitorIdLength)]
    public string? AnonymousVisitorId { get; set; }

    public List<AgentQuestionInput> Questions { get; set; } = new();
}

public class AgentQuestionInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(ChatBotConsts.MaxPromptLength)]
    public string Prompt { get; set; } = string.Empty;

    public BotIntakeStepType StepType { get; set; } = BotIntakeStepType.QuestionCard;

    public bool AllowCustomAnswer { get; set; } = true;

    public bool Required { get; set; } = true;

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? DefaultNextStepKey { get; set; }

    public List<AgentQuestionOptionInput> Options { get; set; } = new();

    public List<AgentQuestionRuleInput> Rules { get; set; } = new();
}

public class AgentQuestionOptionInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxOptionValueLength)]
    public string Value { get; set; } = string.Empty;

    [Required]
    [StringLength(ChatBotConsts.MaxOptionLabelLength)]
    public string Label { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? NextStepKey { get; set; }
}

public class AgentQuestionRuleInput
{
    public int SortOrder { get; set; }

    public BotBranchConditionKind ConditionKind { get; set; }

    [StringLength(ChatBotConsts.MaxConditionFieldLength)]
    public string? ConditionFieldKey { get; set; }

    [StringLength(ChatBotConsts.MaxConditionValueLength)]
    public string? ConditionValue { get; set; }

    public QuestionRuleAction Action { get; set; } = QuestionRuleAction.Next;

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? TargetKey { get; set; }
}

public class PublicBotTurnDto
{
    public Guid BotSessionId { get; set; }

    public Guid ChatSessionId { get; set; }

    public string AnonymousVisitorId { get; set; } = string.Empty;

    public BotSessionStatus Status { get; set; }

    public string? CurrentStepKey { get; set; }

    public string? WelcomeMessage { get; set; }

    public string? CompletionMessage { get; set; }

    public BotPresentation Presentation { get; set; }

    public int StepNumber { get; set; }

    public int StepCount { get; set; }

    public PublicBotQuestionCardDto? Card { get; set; }

    /// <summary>Model or fallback text posted after intake. Empty while the visitor is still answering.</summary>
    public string? AssistantReply { get; set; }

    public List<PublicBotTranscriptItemDto> Transcript { get; set; } = new();
}

public class PublicBotQuestionCardDto
{
    public Guid? MessageId { get; set; }

    public string StepKey { get; set; } = string.Empty;

    public string Prompt { get; set; } = string.Empty;

    public BotIntakeStepType StepType { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public bool IsAnswered { get; set; }

    public string? SelectedReplyValue { get; set; }

    public string? AnswerText { get; set; }

    public List<PublicBotReplyDto> Replies { get; set; } = new();
}

public class PublicBotReplyDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;
}

public class PublicBotTranscriptItemDto
{
    public Guid? MessageId { get; set; }

    public bool FromVisitor { get; set; }

    public string Body { get; set; } = string.Empty;

    public PublicBotQuestionCardDto? Card { get; set; }
}
