namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public static class HooshvareDefinitionMapper
{
    public static HooshvareDefinitionDto ToDto(
        HooshvareDefinition entity,
        HooshvareBusinessLocalizationService? localization = null,
        string? workspaceName = null,
        bool isWorkspaceAvailable = true)
    {
        return new HooshvareDefinitionDto
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Key = entity.Key,
            SourceModule = entity.SourceModule,
            RequiredFeatureName = entity.RequiredFeatureName,
            IsStatic = entity.IsStatic,
            DisplayName = entity.DisplayName,
            Description = entity.Description,
            Kind = entity.Kind,
            LocalizationResourceName = entity.LocalizationResourceName,
            Purpose = entity.Purpose,
            WorkspaceId = entity.WorkspaceId,
            WorkspaceName = workspaceName ?? string.Empty,
            IsWorkspaceAvailable = isWorkspaceAvailable,
            IsEnabled = entity.IsEnabled,
            DefaultEnabled = entity.DefaultEnabled,
            IsPublic = entity.IsPublic,
            PersistChatSession = entity.PersistChatSession,
            SystemPrompt = entity.SystemPrompt,
            ResolvedDisplayName = ResolveDisplayName(entity, localization),
            ResolvedSystemPrompt = localization?.ResolveSystemPrompt(entity) ?? entity.SystemPrompt,
            PromptVersion = entity.PromptVersion,
            EntityVersion = entity.EntityVersion,
            ShortcutPromptsJson = entity.ShortcutPromptsJson,
            RuntimeOptions = entity.RuntimeOptions,
            AllowUserModelSelection = entity.AllowUserModelSelection,
            AllowedModelConfigurationIds = entity.AllowedModelConfigurationIds?.ToList() ?? new List<Guid>(),
            RequiredContextKeys = entity.GetRequiredContextKeys().ToList(),
            AgentToolScope = entity.GetAgentToolScope(),
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            LastModificationTime = entity.LastModificationTime,
            LastModifierId = entity.LastModifierId,
            IsDeleted = entity.IsDeleted,
            DeleterId = entity.DeleterId,
            DeletionTime = entity.DeletionTime
        };
    }

    public static HooshvareDefinitionListDto ToListDto(
        HooshvareDefinition entity,
        HooshvareBusinessLocalizationService? localization = null,
        string? workspaceName = null,
        bool isWorkspaceAvailable = true)
    {
        return new HooshvareDefinitionListDto
        {
            Id = entity.Id,
            Key = entity.Key,
            SourceModule = entity.SourceModule,
            RequiredFeatureName = entity.RequiredFeatureName,
            IsStatic = entity.IsStatic,
            DisplayName = ResolveDisplayName(entity, localization),
            Kind = entity.Kind,
            LocalizationResourceName = entity.LocalizationResourceName,
            Purpose = entity.Purpose,
            WorkspaceId = entity.WorkspaceId,
            WorkspaceName = workspaceName ?? string.Empty,
            IsWorkspaceAvailable = isWorkspaceAvailable,
            IsEnabled = entity.IsEnabled,
            DefaultEnabled = entity.DefaultEnabled,
            IsPublic = entity.IsPublic,
            PersistChatSession = entity.PersistChatSession,
            PromptVersion = entity.PromptVersion,
            EntityVersion = entity.EntityVersion,
            AllowUserModelSelection = entity.AllowUserModelSelection,
            AllowComposerEmoji = entity.RuntimeOptions?.AllowComposerEmoji ?? true,
            AllowComposerAudio = entity.RuntimeOptions?.AllowComposerAudio ?? false,
            AllowComposerAttachment = entity.RuntimeOptions?.AllowComposerAttachment ?? false,
            AllowComposerContext = entity.RuntimeOptions?.AllowComposerContext ?? false,
            McpCount = entity.RuntimeOptions?.AllowedMcpToolNames.Count ?? 0,
            Temperature = entity.RuntimeOptions?.Temperature
        };
    }

    public static HooshvareCatalogItemDto ToCatalogDto(
        HooshvareDefinition entity,
        HooshvareBusinessLocalizationService? localization = null,
        string? workspaceName = null)
    {
        return new HooshvareCatalogItemDto
        {
            Id = entity.Id,
            Key = entity.Key,
            SourceModule = entity.SourceModule,
            RequiredFeatureName = entity.RequiredFeatureName,
            DisplayName = ResolveDisplayName(entity, localization),
            WorkspaceId = entity.WorkspaceId,
            WorkspaceName = workspaceName ?? string.Empty,
            Kind = entity.Kind,
            Purpose = entity.Purpose ?? string.Empty,
            PersistChatSession = entity.PersistChatSession,
            IsPublic = entity.IsPublic,
            PromptVersion = entity.PromptVersion,
            EntityVersion = entity.EntityVersion,
            AllowUserModelSelection = entity.AllowUserModelSelection,
            AllowComposerEmoji = entity.RuntimeOptions?.AllowComposerEmoji ?? true,
            AllowComposerAudio = entity.RuntimeOptions?.AllowComposerAudio ?? false,
            AllowComposerAttachment = entity.RuntimeOptions?.AllowComposerAttachment ?? false,
            AllowComposerContext = entity.RuntimeOptions?.AllowComposerContext ?? false,
            ShortcutPromptsJson = entity.ShortcutPromptsJson,
            RequiredContextKeys = entity.GetRequiredContextKeys().ToList()
        };
    }

    private static string ResolveDisplayName(
        HooshvareDefinition entity,
        HooshvareBusinessLocalizationService? localization)
    {
        return localization?.ResolveDisplayName(entity) ?? entity.DisplayName;
    }
}
