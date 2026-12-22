namespace SufiChain.SufiPlatform.SufiAI;

public static class AIErrorCodes
{
    public const string KnowledgeReviewInvalid = "AI:KnowledgeReviewInvalid";
    public const string KnowledgeReviewDenied = "AI:KnowledgeReviewDenied";
    public const string WorkspaceNameAlreadyExists = "AI:WorkspaceNameAlreadyExists";
    public const string WorkspaceNotFound = "AI:WorkspaceNotFound";
    public const string WorkspaceInUse = "AI:WorkspaceInUse";
    public const string WorkspaceNotActive = "AI:WorkspaceNotActive";
    public const string InvalidProviderConfiguration = "AI:InvalidProviderConfiguration";
    public const string EmbeddingsModelNotConfigured = "AI:EmbeddingsModelNotConfigured";
    public const string EmbeddingsCredentialsMissing = "AI:EmbeddingsCredentialsMissing";
    public const string VectorStoreConfigurationMissing = "AI:VectorStoreConfigurationMissing";
    public const string VectorStoreProviderNotSupported = "AI:VectorStoreProviderNotSupported";
    public const string VectorStoreConfigurationInvalid = "AI:VectorStoreConfigurationInvalid";
    public const string RagUnavailable = "AI:RagUnavailable";
    public const string DocumentSourceNotFound = "AI:DocumentSourceNotFound";
    public const string DocumentIndexingFailed = "AI:DocumentIndexingFailed";
    public const string EmbeddingGenerationFailed = "AI:EmbeddingGenerationFailed";

    /// <summary>The provider retired or no longer serves this model. Data: Model, Capability.</summary>
    public const string EmbeddingModelRetired = "AI:EmbeddingModelRetired";

    /// <summary>An unknown embedding model has no configured vector size. Data: Model.</summary>
    public const string EmbeddingDimensionsRequired = "AI:EmbeddingDimensionsRequired";
    public const string VectorStoreWriteFailed = "AI:VectorStoreWriteFailed";
    public const string VectorSearchFailed = "AI:VectorSearchFailed";
    
    // MCP Tool Error Codes
    public const string MCPToolNotFound = "AI:MCPToolNotFound";
    public const string MCPToolExecutionFailed = "AI:MCPToolExecutionFailed";
    public const string MCPServerNotFound = "AI:MCPServerNotFound";
    public const string MCPServerKeyAlreadyExists = "AI:MCPServerKeyAlreadyExists";
    public const string MCPServerNameAlreadyExists = "AI:MCPServerNameAlreadyExists";
    public const string MCPEndpointInvalid = "AI:MCPEndpointInvalid";
    public const string MCPServerConnectionFailed = "AI:MCPServerConnectionFailed";
    public const string MCPServerNotEnabled = "AI:MCPServerNotEnabled";
    public const string MCPToolParameterBindingFailed = "AI:MCPToolParameterBindingFailed";
    public const string MCPToolPermissionDenied = "AI:MCPToolPermissionDenied";
    public const string MCPDuplicateToolName = "AI:MCPDuplicateToolName";
    public const string MCPHttpTransportNotImplemented = "AI:MCPHttpTransportNotImplemented";
    public const string MCPUserScopedStdioNotSupported = "AI:MCPUserScopedStdioNotSupported";
    public const string MCPUserScopedRequiresUser = "AI:MCPUserScopedRequiresUser";
    public const string MCPUserTokenNotPermitted = "AI:MCPUserTokenNotPermitted";
    public const string MCPStdioConfigInvalid = "AI:MCPStdioConfigInvalid";
    public const string MCPHttpConfigInvalid = "AI:MCPHttpConfigInvalid";
    public const string MCPToolNotExecutableFromCache = "AI:MCPToolNotExecutableFromCache";
    public const string IranMcpTokenVerifyUrlRequired = "AI:IranMcpTokenVerifyUrlRequired";

    public const string GuardModelReply = "AI:GuardModelReply";
    public const string ToolLoopLimitReached = "AI:ToolLoopLimitReached";
    public const string ProviderRequestFailed = "AI:ProviderRequestFailed";

    /// <summary>Usage-log text for <see cref="ProviderRequestFailed"/> when the status code was not stored.</summary>
    public const string ProviderRequestFailedBrief = "AI:ProviderRequestFailedBrief";

    /// <summary>The chat call stayed silent longer than the configured idle budget, or hit an opted-in total cap.</summary>
    public const string ChatReplyTimedOut = "AI:ChatReplyTimedOut";

    /// <summary>The provider rejected the workspace credential (HTTP 401 or 403).</summary>
    public const string ProviderAuthorizationFailed = "AI:ProviderAuthorizationFailed";

    /// <summary>The provider asked the caller to slow down (HTTP 429).</summary>
    public const string ProviderRateLimited = "AI:ProviderRateLimited";

    /// <summary>The provider failed on its side (HTTP 5xx).</summary>
    public const string ProviderUnavailable = "AI:ProviderUnavailable";
    public const string ApiKeyRequired = "AI:ApiKeyRequired";
    public const string NoModelConfigured = "AI:NoModelConfigured";
    public const string ProviderNotSupported = "AI:ProviderNotSupported";
    public const string CapabilityNotSupported = "AI:CapabilityNotSupported";
    public const string McpWorkspaceNotReady = "AI:McpWorkspaceNotReady";
    public const string McpRequiresChatCompletions = "AI:McpRequiresChatCompletions";
    public const string McpProviderNotSupported = "AI:McpProviderNotSupported";
    public const string WorkspaceGuardrailExceeded = "AI:WorkspaceGuardrailExceeded";
    public const string InheritedWorkspaceReadOnly = "AI:InheritedWorkspaceReadOnly";
    public const string InheritedWorkspaceCopyBlocked = "AI:InheritedWorkspaceCopyBlocked";
    public const string InheritedWorkspaceSourceUnavailable = "AI:InheritedWorkspaceSourceUnavailable";
    public const string InheritedWorkspaceSourceInactive = "AI:InheritedWorkspaceSourceInactive";
    public const string InheritedWorkspaceMustBelongToTenant = "AI:InheritedWorkspaceMustBelongToTenant";
    public const string WorkspaceAssignmentHostOnly = "AI:WorkspaceAssignmentHostOnly";
    public const string TenantRequired = "AI:TenantRequired";
    public const string TenantNotFound = "AI:TenantNotFound";
    public const string CannotAssignInheritedWorkspace = "AI:CannotAssignInheritedWorkspace";
    public const string CannotAssignTenantWorkspace = "AI:CannotAssignTenantWorkspace";
    public const string WorkspaceAlreadyAssignedToTenant = "AI:WorkspaceAlreadyAssignedToTenant";
    public const string WorkspaceNotInherited = "AI:WorkspaceNotInherited";
    public const string AssignmentNotFound = "AI:AssignmentNotFound";
    public const string InvalidMaxContextTokens = "AI:InvalidMaxContextTokens";
    public const string InvalidTokenPricing = "AI:InvalidTokenPricing";
    public const string InvalidEmbeddingDimensions = "AI:InvalidEmbeddingDimensions";
    public const string InvalidGuardrailAmount = "AI:InvalidGuardrailAmount";
    public const string InvalidProviderResponse = "AI:InvalidProviderResponse";
    public const string OpenAIResponsesStreamError = "AI:OpenAIResponsesStreamError";
    public const string WebSearchQueryRequired = "AI:WebSearchQueryRequired";
    public const string FeatureDisabled = "AI:FeatureDisabled";
    public const string FileNotFound = "AI:FileNotFound";
    public const string ModelRouteNotFound = "AI:ModelRouteNotFound";
    public const string ModelRouteNotSelectable = "AI:ModelRouteNotSelectable";
    public const string ModelRouteCapabilityMismatch = "AI:ModelRouteCapabilityMismatch";
    public const string ModelRouteRequiresChatCompletions = "AI:ModelRouteRequiresChatCompletions";
    public const string ModelRouteOutsideWorkspace = "AI:ModelRouteOutsideWorkspace";
    public const string ModelRouteNotAllowedForHooshvare = "AI:ModelRouteNotAllowedForHooshvare";
    public const string ModelRouteHooshvareNotFound = "AI:ModelRouteHooshvareNotFound";
    public const string ModelConfigurationNotFound = "AI:ModelConfigurationNotFound";
    public const string WorkspaceDefaultRequiresChatCompletion = "AI:WorkspaceDefaultRequiresChatCompletion";
    public const string WorkspaceDefaultRequiresEnabledConfiguration = "AI:WorkspaceDefaultRequiresEnabledConfiguration";
    public const string CannotDeleteWorkspaceDefault = "AI:CannotDeleteWorkspaceDefault";
    public const string ImageInputNotSupported = "AI:ImageInputNotSupported";
    public const string FileInputNotSupported = "AI:FileInputNotSupported";
    public const string ReasoningNotSupported = "AI:ReasoningNotSupported";
    public const string ReasoningEffortNotAllowed = "AI:ReasoningEffortNotAllowed";
    public const string PdfNotSupportedByToolTurn = "AI:PdfNotSupportedByToolTurn";
    public const string AICreditsExhausted = "SufiAI:AICreditsExhausted";
}
