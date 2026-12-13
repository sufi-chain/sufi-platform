namespace SufiChain.SufiPlatform.SufiAI.Hooshvare;

public static class AIHooshvareErrorCodes
{
    public const string Namespace = "AIHooshvare";

    public const string HooshvareNotFound = Namespace + ":HooshvareNotFound";
    public const string HooshvareDisabled = Namespace + ":HooshvareDisabled";
    public const string AgentNotInPlan = Namespace + ":AgentNotInPlan";
    public const string StaticHooshvareCannotBeDeleted = Namespace + ":StaticHooshvareCannotBeDeleted";
    public const string WorkspaceRequired = Namespace + ":WorkspaceRequired";
    public const string WorkspaceNotFound = Namespace + ":WorkspaceNotFound";
    public const string InvalidWorkspace = Namespace + ":InvalidWorkspace";
    public const string PlaygroundSessionNotFound = Namespace + ":PlaygroundSessionNotFound";
    public const string InvalidPlaygroundConfiguration = Namespace + ":InvalidPlaygroundConfiguration";
    public const string ProposalNotFound = Namespace + ":ProposalNotFound";
    public const string ProposalNotReviewed = Namespace + ":ProposalNotReviewed";
    public const string StaleProposal = Namespace + ":StaleProposal";
    public const string InvalidCoachProposal = Namespace + ":InvalidCoachProposal";
    public const string SeedIdentityMismatch = Namespace + ":SeedIdentityMismatch";
    public const string PlatformSeedNotFound = Namespace + ":PlatformSeedNotFound";
    public const string MissingRequiredContext = Namespace + ":MissingRequiredContext";
    public const string InvalidContextValue = Namespace + ":InvalidContextValue";
    public const string InvalidContextJson = Namespace + ":InvalidContextJson";
    public const string McpWorkspaceNotReady = Namespace + ":McpWorkspaceNotReady";
    public const string McpRequiresChatCompletions = Namespace + ":McpRequiresChatCompletions";
    public const string McpProviderNotSupported = Namespace + ":McpProviderNotSupported";
    public const string McpProviderResponseInvalid = Namespace + ":McpProviderResponseInvalid";
    public const string NotAuthenticated = Namespace + ":NotAuthenticated";
    public const string PinnedLimitReached = Namespace + ":PinnedLimitReached";
    public const string UserShortcutLimitReached = Namespace + ":UserShortcutLimitReached";
    public const string UserShortcutStorageFull = Namespace + ":UserShortcutStorageFull";
    public const string InvalidUserShortcut = Namespace + ":InvalidUserShortcut";
    public const string RagSourceDoesNotUseProjects = Namespace + ":RagSourceDoesNotUseProjects";
    public const string KnowledgeFileTypeNotSupported = Namespace + ":KnowledgeFileTypeNotSupported";
    public const string KnowledgeLegacyWordNotSupported = Namespace + ":KnowledgeLegacyWordNotSupported";
    public const string KnowledgeConversionRequiresVision = Namespace + ":KnowledgeConversionRequiresVision";
    public const string KnowledgeConversionEmpty = Namespace + ":KnowledgeConversionEmpty";
    public const string KnowledgeConversionFailed = Namespace + ":KnowledgeConversionFailed";
    public const string KnowledgeIndexingFailed = Namespace + ":KnowledgeIndexingFailed";
    public const string KnowledgeRagUnavailable = Namespace + ":KnowledgeRagUnavailable";
    public const string KnowledgeFileNotInLibrary = Namespace + ":KnowledgeFileNotInLibrary";
    public const string KnowledgeFileTooLarge = Namespace + ":KnowledgeFileTooLarge";
    public const string InvalidAgentToolScope = Namespace + ":InvalidAgentToolScope";
    public const string HostApprovalRuleCannotBeRemoved = Namespace + ":HostApprovalRuleCannotBeRemoved";
    public const string AgentRunLeaseRejected = Namespace + ":AgentRunLeaseRejected";
    public const string AgentRunNotSuspended = Namespace + ":AgentRunNotSuspended";
    public const string AgentRunNotCompleted = Namespace + ":AgentRunNotCompleted";
    public const string ContextHardStop = Namespace + ":ContextHardStop";
    public const string MemoryEraseNotAllowed = Namespace + ":MemoryEraseNotAllowed";
}
