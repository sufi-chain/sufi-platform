using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinitionDto : FullAuditedEntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public string? WelcomeMessage { get; set; }

    public string? CompletionMessage { get; set; }

    public string DefaultConversationKind { get; set; } = "Support";

    public string DefaultAccessMode { get; set; } = "PublicAnonymous";

    public string? PromptTemplateName { get; set; }

    public string? PromptVariablesJson { get; set; }

    public string? AiWorkspaceName { get; set; }

    public bool AiEnabled { get; set; }

    public BotHandoffMode HandoffMode { get; set; }

    public Guid? IntakeFlowId { get; set; }
}

public class CreateBotDefinitionInput
{
    [Required]
    [StringLength(ChatBotConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(ChatBotConsts.MaxSlugLength)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(ChatBotConsts.MaxMessageLength)]
    public string? WelcomeMessage { get; set; }

    [StringLength(ChatBotConsts.MaxMessageLength)]
    public string? CompletionMessage { get; set; }

    [StringLength(ChatBotConsts.MaxKindLength)]
    public string DefaultConversationKind { get; set; } = "Support";

    [StringLength(ChatBotConsts.MaxKindLength)]
    public string DefaultAccessMode { get; set; } = "PublicAnonymous";

    [StringLength(ChatBotConsts.MaxPromptTemplateNameLength)]
    public string? PromptTemplateName { get; set; }

    [StringLength(ChatBotConsts.MaxPromptVariablesJsonLength)]
    public string? PromptVariablesJson { get; set; }

    [StringLength(ChatBotConsts.MaxWorkspaceNameLength)]
    public string? AiWorkspaceName { get; set; }

    public bool AiEnabled { get; set; }

    public BotHandoffMode HandoffMode { get; set; }
}

public class UpdateBotDefinitionInput : CreateBotDefinitionInput
{
    public bool IsEnabled { get; set; }
}

public class GetBotDefinitionsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }

    public bool? IsEnabled { get; set; }
}

public class BotPublicConfigDto
{
    public Guid BotDefinitionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? WelcomeMessage { get; set; }

    public BotPresentation Presentation { get; set; }

    public string BindingKey { get; set; } = string.Empty;
}
