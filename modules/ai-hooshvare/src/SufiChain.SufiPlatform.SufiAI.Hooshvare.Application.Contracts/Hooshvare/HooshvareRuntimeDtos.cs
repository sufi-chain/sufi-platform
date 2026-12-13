using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare
{
    public class HooshvareCatalogItemDto : EntityDto<Guid>
    {
        public string? Key { get; set; }

        public string SourceModule { get; set; } = string.Empty;

        public string? RequiredFeatureName { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public string WorkspaceName { get; set; } = string.Empty;

        public Guid WorkspaceId { get; set; }

        public HooshvareKind Kind { get; set; }

        public string Purpose { get; set; } = string.Empty;

        public bool PersistChatSession { get; set; }

        public bool IsPublic { get; set; }

        public int PromptVersion { get; set; }

        public int EntityVersion { get; set; }

        public bool AllowUserModelSelection { get; set; }

        public bool AllowComposerEmoji { get; set; } = true;

        public bool AllowComposerAudio { get; set; }

        public bool AllowComposerAttachment { get; set; }

        public bool AllowComposerContext { get; set; }

        public string? ShortcutPromptsJson { get; set; }

        public List<string> RequiredContextKeys { get; set; } = new();
    }

    public class PlatformHooshvareRuntimeDto : EntityDto<Guid>
    {
        public string? Key { get; set; }

        public string SourceModule { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }
    }

    public class GetHooshvareCatalogInput
    {
        public HooshvareKind? Kind { get; set; }

        public string? Purpose { get; set; }

        public bool IncludePublicOnly { get; set; }
    }

    public class HooshvareChatMessageDto
    {
        public string Role { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public List<HooshvareChatContentPartDto> ContentParts { get; set; } = new();
    }

    public class HooshvareChatContentPartDto
    {
        public string Type { get; set; } = string.Empty;
        public string? Text { get; set; }
        public string? MimeType { get; set; }
        public string? DataUrl { get; set; }
        public string? FileName { get; set; }
    }

    public class HooshvareRuntimeRequestDto
    {
        /// <summary>Optional live-progress correlation. Delivery is scoped to the authenticated user.</summary>
        public Guid? ProgressTurnId { get; set; }

        [Required]
        public Guid HooshvareId { get; set; }

        [Required]
        public string Message { get; set; } = string.Empty;

        public List<HooshvareChatContentPartDto> MessageContentParts { get; set; } = new();

        /// <summary>Session-scoped uploads validated by the owning application service.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public List<Guid> AttachmentFileIds { get; set; } = new();

        public List<HooshvareChatMessageDto> ConversationHistory { get; set; } = new();

        public Guid? SessionId { get; set; }

        /// <summary>Idempotency key for the user line. A tool retry posts the same message once.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public Guid? UserMessageId { get; set; }

        public string? LinkedEntityType { get; set; }

        public string? LinkedEntityId { get; set; }

        public string? MetadataJson { get; set; }

        public string? SessionSummary { get; set; }

        public bool? PersistChatSession { get; set; }

        public float? Temperature { get; set; }

        /// <summary>Set by the owning application service, never by incoming chat JSON.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public SufiAIJsonResponseSchema? ResponseSchema { get; set; }

        public Guid? ModelConfigurationId { get; set; }

        public string? ReasoningEffort { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public List<string> McpToolNames { get; set; } = new();

        /// <summary>Answer without MCP tools after a tool server failure. Never set from incoming chat JSON.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public bool SuppressMcpTools { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        [System.Runtime.Serialization.IgnoreDataMember]
        public string? InstructionPreamble { get; set; }
    }

    public class HooshvareRuntimeResultDto
    {
        public string? FinishReason { get; set; }

        public Guid HooshvareId { get; set; }

        public string Message { get; set; } = string.Empty;

        public string WorkspaceName { get; set; } = string.Empty;

        public Guid WorkspaceId { get; set; }

        public bool PersistedChatSession { get; set; }

        public Guid? SessionId { get; set; }

        public int PromptVersion { get; set; }

        public string EffectiveConfigurationFingerprint { get; set; } = string.Empty;

        public bool HasActiveOverride { get; set; }

        public string? Model { get; set; }

        public Guid? ModelConfigurationId { get; set; }

        public int? TotalTokens { get; set; }

        public int? InputTokens { get; set; }

        public int? OutputTokens { get; set; }

        public bool UsedRag { get; set; }

        public bool UsedMcp { get; set; }

        public int RetrievedChunkCount { get; set; }

        public HooshvareWebResearchDto WebResearch { get; set; } = new();
        public HooshvareRagSearchDiagnosticsDto RagSearch { get; set; } = new();

        public Guid? ResolvedRagProjectId { get; set; }

        /// <summary>
        /// Workspace the RAG search actually ran against. Differs from <see cref="WorkspaceName"/>
        /// when HelpDesk indexes into the project's RagIndexing workspace.
        /// </summary>
        public string? ResolvedRagWorkspaceName { get; set; }

        public List<Guid> RejectedRagProjectIds { get; set; } = new();

        public List<HooshvareRagCitationDto> Citations { get; set; } = new();

        public HooshvareContextUsageDto ContextUsage { get; set; } = new();
    }

    public class HooshvareRagCitationDto
    {
        public string DocumentId { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string SourceName { get; set; } = string.Empty;

        public string Snippet { get; set; } = string.Empty;

        public float Score { get; set; }
    }

    /// <summary>
    /// One agent-desk turn. The model and tools come from the workspace. There is no hooshvare definition.
    /// </summary>
    public class ChatAgentDirectTurnRequestDto
    {
        public string Message { get; set; } = string.Empty;

        public List<HooshvareChatMessageDto> ConversationHistory { get; set; } = new();

        public string? SystemText { get; set; }

        public List<string> McpToolNames { get; set; } = new();

        public Guid? SessionId { get; set; }

        public bool SuppressMcpTools { get; set; }

        public Guid? ModelConfigurationId { get; set; }

        public string? ReasoningEffort { get; set; }

        /// <summary>Live tool-progress group. Set by the desk after it joins the turn.</summary>
        public Guid? ProgressTurnId { get; set; }
    }
}
