using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;

public class BotIntakeFlowDto : EntityDto<Guid>
{
    public Guid BotDefinitionId { get; set; }

    public int Version { get; set; }

    public bool IsPublished { get; set; }

    public DateTime? PublishedAt { get; set; }

    public List<BotIntakeStepDto> Steps { get; set; } = new();
}

public class BotIntakeStepDto : EntityDto<Guid>
{
    public string Key { get; set; } = string.Empty;

    public BotIntakeStepType StepType { get; set; }

    public BotPresentation Presentation { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool AllowCustomAnswer { get; set; }

    public string? DefaultNextStepKey { get; set; }

    public List<BotIntakeStepOptionDto> Options { get; set; } = new();

    public List<BotIntakeBranchRuleDto> BranchRules { get; set; } = new();
}

public class BotIntakeStepOptionDto : EntityDto<Guid>
{
    public int SortOrder { get; set; }

    public string Value { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string? NextStepKey { get; set; }
}

public class BotIntakeBranchRuleDto : EntityDto<Guid>
{
    public int SortOrder { get; set; }

    public BotBranchConditionKind ConditionKind { get; set; }

    public string? ConditionFieldKey { get; set; }

    public string? ConditionValue { get; set; }

    public string? NextStepKey { get; set; }
}

public class CreateBotIntakeFlowInput
{
    [Required]
    public Guid BotDefinitionId { get; set; }

    public List<BotIntakeStepInput> Steps { get; set; } = new();
}

public class SaveBotIntakeFlowStepsInput
{
    public List<BotIntakeStepInput> Steps { get; set; } = new();
}

public class BotIntakeStepInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string Key { get; set; } = string.Empty;

    public BotIntakeStepType StepType { get; set; }

    public BotPresentation Presentation { get; set; } = BotPresentation.Chat;

    [Required]
    [StringLength(ChatBotConsts.MaxPromptLength)]
    public string Prompt { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool AllowCustomAnswer { get; set; }

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? DefaultNextStepKey { get; set; }

    public List<BotIntakeStepOptionInput> Options { get; set; } = new();

    public List<BotIntakeBranchRuleInput> BranchRules { get; set; } = new();
}

public class BotIntakeStepOptionInput
{
    public int SortOrder { get; set; }

    [Required]
    [StringLength(ChatBotConsts.MaxOptionValueLength)]
    public string Value { get; set; } = string.Empty;

    [Required]
    [StringLength(ChatBotConsts.MaxOptionLabelLength)]
    public string Label { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? NextStepKey { get; set; }
}

public class BotIntakeBranchRuleInput
{
    public int SortOrder { get; set; }

    public BotBranchConditionKind ConditionKind { get; set; }

    [StringLength(ChatBotConsts.MaxConditionFieldLength)]
    public string? ConditionFieldKey { get; set; }

    [StringLength(ChatBotConsts.MaxConditionValueLength)]
    public string? ConditionValue { get; set; }

    [StringLength(ChatBotConsts.MaxStepKeyLength)]
    public string? NextStepKey { get; set; }
}
