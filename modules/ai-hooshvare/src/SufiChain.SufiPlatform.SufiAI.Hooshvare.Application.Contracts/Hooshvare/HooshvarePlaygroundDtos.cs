using System.ComponentModel.DataAnnotations;

using SufiChain.SufiPlatform.Application.Dtos;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareEditableConfigurationDto

{

    [Required]

    [StringLength(HooshvareConsts.MaxSystemPromptLength)]

    public string SystemPrompt { get; set; } = string.Empty;



    public Guid WorkspaceId { get; set; }



    [Range(0d, 2d)]

    public float? Temperature { get; set; }



    public bool UseMcpTools { get; set; }



    public List<string> AllowedMcpToolNames { get; set; } = new();



    public bool UseWebSearch { get; set; }
    [Range(1, 10)] public int? WebSearchMaxResults { get; set; }
    [Range(0, 5)] public int? WebSearchMaxPagesToFetch { get; set; }

    public bool UseRag { get; set; }



    [Range(1, 100)]

    public int? RagTopK { get; set; }



    [Range(0d, 1d)]

    public float? RagMinSimilarity { get; set; }



    [Range(0d, 1d)]

    public float? RagArticleExpandMinSimilarity { get; set; }



    [Range(1, 50)]

    public int? RagArticleExpandMaxResults { get; set; }



    [StringLength(128)]

    public string? RagSourceName { get; set; }



    public bool RagFilterByProjectId { get; set; }



    public Dictionary<string, string> RagMetadataFilters { get; set; } = new();



    public List<Guid> RagProjectIds { get; set; } = new();



    public bool AllowComposerEmoji { get; set; } = true;



    public bool AllowComposerAudio { get; set; }



    public bool AllowComposerAttachment { get; set; }



    public bool AllowComposerContext { get; set; }

}



public class HooshvareEffectiveConfigurationDto : HooshvareEditableConfigurationDto

{

    public string WorkspaceName { get; set; } = string.Empty;



    public string Fingerprint { get; set; } = string.Empty;



    public int PromptVersion { get; set; }



    public int EntityVersion { get; set; }



    public bool HasActiveOverride { get; set; }



    public bool IsSeedStale { get; set; }

}



public class HooshvarePlaygroundDefinitionDto : EntityDto<Guid>

{

    public string? Key { get; set; }



    public string DisplayName { get; set; } = string.Empty;



    public HooshvareKind Kind { get; set; }



    public bool IsStatic { get; set; }



    public bool HasActiveOverride { get; set; }



    public HooshvareEffectiveConfigurationDto EffectiveConfiguration { get; set; } = new();



    /// <summary>

    /// Required <c>hooshvareContext</c> keys that must be supplied on each playground preview.

    /// </summary>

    public List<string> RequiredContextKeys { get; set; } = new();



    public List<HooshvarePlaygroundContextFieldDto> ContextFields { get; set; } = new();



    public List<HooshvarePlaygroundWorkspaceDto> AvailableWorkspaces { get; set; } = new();



    public List<HooshvarePlaygroundMcpToolDto> AvailableMcpTools { get; set; } = new();



    public List<HooshvarePlaygroundRagProjectDto> AvailableRagProjects { get; set; } = new();



    public string? RagProjectsLoadError { get; set; }



    public bool IsRagAvailable { get; set; }



    public bool AllowUserModelSelection { get; set; }



    public List<Guid> AllowedModelConfigurationIds { get; set; } = new();

}



public class HooshvarePlaygroundContextFieldDto

{

    public string Key { get; set; } = string.Empty;



    public HooshvareContextFieldKind ValueKind { get; set; }



    public bool Required { get; set; } = true;



    public string? DependsOn { get; set; }



    public string? Source { get; set; }



    public int? MaxLength { get; set; }



    public List<string> AllowedValues { get; set; } = new();

}



public class HooshvarePlaygroundCatalogItemDto

{

    public string Value { get; set; } = string.Empty;



    public string Label { get; set; } = string.Empty;

}



public class GetHooshvarePlaygroundCatalogInput

{

    [Required]

    [StringLength(64)]

    public string Source { get; set; } = string.Empty;



    [StringLength(256)]

    public string? ParentValue { get; set; }



    [StringLength(256)]

    public string? Filter { get; set; }



    public Guid? PlaygroundSessionId { get; set; }

}



public class GetHooshvarePlaygroundContextValuesInput

{

    [Required]

    [StringLength(64)]

    public string Source { get; set; } = string.Empty;



    [StringLength(256)]

    public string? Value { get; set; }



    [StringLength(256)]

    public string? ParentValue { get; set; }



    public Guid? PlaygroundSessionId { get; set; }

}



public class HooshvarePlaygroundContextValuesDto

{

    public Dictionary<string, string> Values { get; set; } = new(StringComparer.OrdinalIgnoreCase);

}



public class HooshvarePlaygroundRagProjectDto : EntityDto<Guid>

{

    public string Name { get; set; } = string.Empty;



    public string Slug { get; set; } = string.Empty;



    public bool IsActive { get; set; }



    public string SourceName { get; set; } = string.Empty;



    public bool IsRagReady { get; set; }



    public bool HasRagIndexingAssignment { get; set; }



    public Guid? RagIndexingHooshvareId { get; set; }



    public string? ReadinessMessage { get; set; }

}



public class HooshvarePlaygroundWorkspaceDto : EntityDto<Guid>

{

    public string Name { get; set; } = string.Empty;



    public string Model { get; set; } = string.Empty;



    public bool IsActive { get; set; }



    public bool IsInherited { get; set; }

}



public class HooshvarePlaygroundMcpToolDto

{

    public string Name { get; set; } = string.Empty;



    public string Description { get; set; } = string.Empty;



    public string? Source { get; set; }

    public bool ReadOnly { get; set; }

}



public class GetHooshvarePlaygroundSessionsInput

{

    public Guid HooshvareId { get; set; }



    [Range(1, 100)]

    public int MaxResultCount { get; set; } = 50;

}



public class CreateHooshvarePlaygroundSessionInput

{

    public Guid HooshvareId { get; set; }



    [StringLength(256)]

    public string? Title { get; set; }

}



public class HooshvarePlaygroundSessionDto : EntityDto<Guid>

{

    public Guid HooshvareId { get; set; }



    public string Title { get; set; } = string.Empty;



    public DateTime CreationTime { get; set; }



    public DateTime? LastModificationTime { get; set; }

}



public class HooshvarePlaygroundMessageDto : EntityDto<Guid>

{

    public string Role { get; set; } = string.Empty;



    public string Content { get; set; } = string.Empty;



    public DateTime CreationTime { get; set; }

}



public class HooshvarePlaygroundSessionDetailDto

{

    public HooshvarePlaygroundSessionDto Session { get; set; } = new();



    public HooshvarePlaygroundDraftDto Draft { get; set; } = new();



    public List<HooshvarePlaygroundMessageDto> Messages { get; set; } = new();



    public HooshvarePlaygroundPreviewResultDto? LastPreview { get; set; }



    public List<HooshvareImprovementProposalDto> Proposals { get; set; } = new();

}



public class HooshvarePlaygroundDraftDto : HooshvareEditableConfigurationDto

{

    public string WorkspaceName { get; set; } = string.Empty;



    public string BaseConfigurationFingerprint { get; set; } = string.Empty;

}



public class UpdateHooshvarePlaygroundDraftInput : HooshvareEditableConfigurationDto

{

}



public class HooshvarePlaygroundPreviewInput

{

    [Required]

    [StringLength(HooshvareConsts.MaxPreviewMessageLength)]

    public string Message { get; set; } = string.Empty;



    public string? MetadataJson { get; set; }



    public Guid? ModelConfigurationId { get; set; }

    public string? ReasoningEffort { get; set; }

}



public class HooshvarePlaygroundPreviewResultDto

{

    public string Message { get; set; } = string.Empty;



    public string? Model { get; set; }



    public Guid? ModelConfigurationId { get; set; }



    public string? ModelDisplayName { get; set; }



    public int? TotalTokens { get; set; }



    public int? InputTokens { get; set; }



    public int? OutputTokens { get; set; }



    public string EffectiveConfigurationFingerprint { get; set; } = string.Empty;



    public HooshvarePlaygroundDiagnosticsDto Diagnostics { get; set; } = new();

}



public class HooshvarePlaygroundDiagnosticsDto

{

    public bool UsedRag { get; set; }



    public int RetrievedChunkCount { get; set; }

    public HooshvareWebResearchDto WebResearch { get; set; } = new();
    public HooshvareRagSearchDiagnosticsDto RagSearch { get; set; } = new();


    public Guid? ResolvedRagProjectId { get; set; }



    public List<Guid> RejectedRagProjectIds { get; set; } = new();



    public bool UsedMcp { get; set; }



    public List<string> ResolvedMcpToolNames { get; set; } = new();



    public List<HooshvarePlaygroundMcpDiagnosticDto> McpDiagnostics { get; set; } = new();



    public HooshvareContextUsageDto ContextUsage { get; set; } = new();

}



public class HooshvarePlaygroundMcpDiagnosticDto

{

    public string ToolName { get; set; } = string.Empty;



    public string Code { get; set; } = string.Empty;



    public string Message { get; set; } = string.Empty;

}



public class GenerateHooshvareImprovementProposalInput

{

    public List<Guid> MessageIds { get; set; } = new();

}



public class ReviewHooshvareImprovementProposalInput

{

    public bool Approved { get; set; }

}



public class ApplyHooshvareImprovementProposalInput

{

    [Required]

    public string ExpectedBaseFingerprint { get; set; } = string.Empty;

}



public class HooshvareImprovementProposalDto : EntityDto<Guid>

{

    public Guid SessionId { get; set; }



    public Guid HooshvareId { get; set; }



    public string BaseFingerprint { get; set; } = string.Empty;



    public HooshvareEditableConfigurationDto ProposedConfiguration { get; set; } = new();



    public string Rationale { get; set; } = string.Empty;



    public HooshvareImprovementProposalStatus Status { get; set; }



    public List<HooshvareConfigurationDiffDto> Diffs { get; set; } = new();



    public DateTime CreationTime { get; set; }



    public DateTime? ReviewedTime { get; set; }



    public DateTime? AppliedTime { get; set; }

}



public class HooshvareConfigurationDiffDto

{

    public string Field { get; set; } = string.Empty;



    public string? CurrentValue { get; set; }



    public string? ProposedValue { get; set; }

}

