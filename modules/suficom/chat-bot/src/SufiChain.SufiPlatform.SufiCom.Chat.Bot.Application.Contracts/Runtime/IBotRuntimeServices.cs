using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public interface IBotConversationOrchestrator : IApplicationService
{
    Task<PublicBotTurnDto> StartAsync(StartPublicBotInput input);

    Task<PublicBotTurnDto> MessageAsync(PublicBotMessageInput input);

    Task<PublicBotTurnDto> StartAgentAsync(StartAgentQuestionsInput input);
}

/// <summary>
/// Loads a published SufiForms definition as a question script.
/// Registered by the forms module. Absent when forms are not composed.
/// </summary>
public interface IFormQuestionCatalogReader
{
    Task<QuestionScriptDto?> FindPublishedAsync(Guid formDefinitionId);
}

public class QuestionScriptDto
{
    public QuestionRunMode Mode { get; set; }

    public List<QuestionStepDto> Steps { get; set; } = new();
}

public class QuestionStepDto
{
    public string Key { get; set; } = string.Empty;

    public string Prompt { get; set; } = string.Empty;

    public BotIntakeStepType StepType { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public bool Required { get; set; } = true;

    public string? DefaultNextStepKey { get; set; }

    public List<QuestionOptionDto> Options { get; set; } = new();

    public List<QuestionRuleDto> Rules { get; set; } = new();
}

public class QuestionOptionDto
{
    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string? NextStepKey { get; set; }
}

public class QuestionRuleDto
{
    public Guid Id { get; set; }

    public int SortOrder { get; set; }

    public BotBranchConditionKind ConditionKind { get; set; }

    public string? ConditionFieldKey { get; set; }

    public string? ConditionValue { get; set; }

    public QuestionRuleAction Action { get; set; }

    public string? TargetKey { get; set; }
}
