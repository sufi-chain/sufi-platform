using System;

using System.ComponentModel.DataAnnotations;

using SufiChain.SufiPlatform.Application.Dtos;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    public class HooshvareDefinitionDto : FullAuditedEntityDto<Guid>

    {

        public Guid? TenantId { get; set; }



        public string? Key { get; set; }



        public string SourceModule { get; set; } = string.Empty;



        public string? RequiredFeatureName { get; set; }



        public bool IsStatic { get; set; }



        public string DisplayName { get; set; } = string.Empty;



        /// <summary>

        /// Culture-resolved display name for UI when <see cref="DisplayName"/> stores a business localization key.

        /// </summary>

        public string? ResolvedDisplayName { get; set; }



        public string? Description { get; set; }



        public HooshvareKind Kind { get; set; }



        public string? LocalizationResourceName { get; set; }



        public string Purpose { get; set; } = string.Empty;



        public Guid WorkspaceId { get; set; }



        /// <summary>

        /// Resolved workspace display name for UI (not persisted on the hooshvare).

        /// </summary>

        public string? WorkspaceName { get; set; }

        public bool IsWorkspaceAvailable { get; set; } = true;



        public bool IsEnabled { get; set; }



        public bool DefaultEnabled { get; set; }



        public bool IsPublic { get; set; }



        public bool PersistChatSession { get; set; }



        public string SystemPrompt { get; set; } = string.Empty;



        /// <summary>

        /// Culture-resolved system prompt for UI when <see cref="SystemPrompt"/> stores a business localization key.

        /// </summary>

        public string? ResolvedSystemPrompt { get; set; }



        public int PromptVersion { get; set; }



        public int EntityVersion { get; set; }



        public string? ShortcutPromptsJson { get; set; }



        public HooshvareRuntimeOptions RuntimeOptions { get; set; } = new();



        public bool AllowUserModelSelection { get; set; }



        public List<Guid> AllowedModelConfigurationIds { get; set; } = new();



        public List<string> RequiredContextKeys { get; set; } = new();



        public bool HasActiveOverride { get; set; }

        /// <summary>
        /// sufi-chain#384 slice 5: agent tool scope (ReadOnly, Full), or null to inherit the user's own rights.
        /// </summary>
        public string? AgentToolScope { get; set; }

    }



    public class HooshvareDefinitionListDto : EntityDto<Guid>

    {

        public string? Key { get; set; }



        public string SourceModule { get; set; } = string.Empty;



        public string? RequiredFeatureName { get; set; }



        public bool IsStatic { get; set; }



        public string DisplayName { get; set; } = string.Empty;



        public HooshvareKind Kind { get; set; }



        public string? LocalizationResourceName { get; set; }



        public string Purpose { get; set; } = string.Empty;



        public Guid WorkspaceId { get; set; }



        /// <summary>

        /// Resolved workspace display name for UI (not persisted on the hooshvare).

        /// </summary>

        public string? WorkspaceName { get; set; }

        public bool IsWorkspaceAvailable { get; set; } = true;



        public bool IsEnabled { get; set; }



        public bool DefaultEnabled { get; set; }



        public bool IsPublic { get; set; }



        public bool PersistChatSession { get; set; }



        public int PromptVersion { get; set; }



        public int EntityVersion { get; set; }



        public bool AllowUserModelSelection { get; set; }



        public bool AllowComposerEmoji { get; set; } = true;



        public bool AllowComposerAudio { get; set; }



        public bool AllowComposerAttachment { get; set; }



        public bool AllowComposerContext { get; set; }



        public bool HasActiveOverride { get; set; }

        /// <summary>
        /// sufi-chain#384 slice 5: agent tool scope (ReadOnly, Full), or null to inherit the user's own rights.
        /// </summary>
        public string? AgentToolScope { get; set; }

        /// <summary>Configured MCP tools on this agent. Empty when none are allowed.</summary>
        public int McpCount { get; set; }

        /// <summary>Stored chat temperature. Null means the provider default.</summary>
        public float? Temperature { get; set; }

    }



    public class GetHooshvareDefinitionsInput : PagedAndSortedResultRequestDto

    {

        public string? Filter { get; set; }



        public HooshvareKind? Kind { get; set; }



        public string? Purpose { get; set; }



        public string? SourceModule { get; set; }



        /// <summary>

        /// When set, returns hooshvares whose <see cref="HooshvareDefinitionListDto.SourceModule"/> starts with this value

        /// (e.g. <c>HelpDesk</c> matches <c>HelpDesk.LiveChat</c>, <c>HelpDesk.KnowledgeBase</c>).

        /// </summary>

        public string? SourceModulePrefix { get; set; }



        public bool? IsEnabled { get; set; }



        public bool? IsPublic { get; set; }

    }



    public class SetHooshvarePinnedInput

    {

        public bool Pinned { get; set; }

    }



    public class CreateHooshvareDefinitionDto

    {

        [Required]

        [StringLength(HooshvareConsts.MaxSourceModuleLength)]

        public string SourceModule { get; set; } = string.Empty;



        [Required]

        [StringLength(HooshvareConsts.MaxDisplayNameLength)]

        public string DisplayName { get; set; } = string.Empty;



        [StringLength(HooshvareConsts.MaxDescriptionLength)]

        public string? Description { get; set; }



        public HooshvareKind Kind { get; set; } = HooshvareKind.Copilot;



        [StringLength(HooshvareConsts.MaxLocalizationResourceNameLength)]

        public string? LocalizationResourceName { get; set; }



        [Required]

        [StringLength(HooshvareConsts.MaxPurposeLength)]

        public string Purpose { get; set; } = string.Empty;



        [Required]

        public Guid WorkspaceId { get; set; }



        public bool IsPublic { get; set; }



        public bool PersistChatSession { get; set; }



        /// <summary>
        /// Persisted active flag. Same field the list Status column and edit switch read/write.
        /// </summary>
        public bool IsEnabled { get; set; } = true;



        [Required]

        [StringLength(HooshvareConsts.MaxSystemPromptLength)]

        public string SystemPrompt { get; set; } = string.Empty;



        [StringLength(HooshvareConsts.MaxShortcutPromptsJsonLength)]

        public string? ShortcutPromptsJson { get; set; }



        public HooshvareRuntimeOptions RuntimeOptions { get; set; } = new();



        public bool AllowUserModelSelection { get; set; }



        public List<Guid> AllowedModelConfigurationIds { get; set; } = new();

        /// <summary>
        /// sufi-chain#384 slice 5: agent tool scope (ReadOnly, Full), or null to inherit the user's own rights.
        /// </summary>
        [StringLength(32)]
        public string? AgentToolScope { get; set; }

    }



    public class UpdateHooshvareDefinitionDto

    {

        [Required]

        [StringLength(HooshvareConsts.MaxDisplayNameLength)]

        public string DisplayName { get; set; } = string.Empty;



        [StringLength(HooshvareConsts.MaxDescriptionLength)]

        public string? Description { get; set; }



        public HooshvareKind Kind { get; set; } = HooshvareKind.Copilot;



        [StringLength(HooshvareConsts.MaxLocalizationResourceNameLength)]

        public string? LocalizationResourceName { get; set; }



        [Required]

        [StringLength(HooshvareConsts.MaxPurposeLength)]

        public string Purpose { get; set; } = string.Empty;



        [Required]

        public Guid WorkspaceId { get; set; }



        public bool IsPublic { get; set; }



        public bool PersistChatSession { get; set; }



        public bool IsEnabled { get; set; }



        [Required]

        [StringLength(HooshvareConsts.MaxSystemPromptLength)]

        public string SystemPrompt { get; set; } = string.Empty;



        [StringLength(HooshvareConsts.MaxShortcutPromptsJsonLength)]

        public string? ShortcutPromptsJson { get; set; }



        public HooshvareRuntimeOptions RuntimeOptions { get; set; } = new();



        public bool AllowUserModelSelection { get; set; }



        public List<Guid> AllowedModelConfigurationIds { get; set; } = new();

        /// <summary>
        /// sufi-chain#384 slice 5: agent tool scope (ReadOnly, Full), or null to inherit the user's own rights.
        /// </summary>
        [StringLength(32)]
        public string? AgentToolScope { get; set; }

    }

    public class ReassignHooshvareWorkspaceInput
    {
        public Guid? SourceWorkspaceId { get; set; }

        [Required]
        public Guid TargetWorkspaceId { get; set; }
    }

    public class ReassignHooshvareWorkspaceResultDto
    {
        public int UpdatedCount { get; set; }
    }

    public class HooshvarePlatformSeedDto
    {
        public string DisplayName { get; set; } = string.Empty;

        public string SystemPrompt { get; set; } = string.Empty;

        public string? ShortcutPromptsJson { get; set; }

        public bool PersistChatSession { get; set; }

        public bool IsPublic { get; set; }

        public bool AllowUserModelSelection { get; set; }

        public List<Guid> AllowedModelConfigurationIds { get; set; } = new();

        public HooshvareRuntimeOptions RuntimeOptions { get; set; } = new();
    }

}

