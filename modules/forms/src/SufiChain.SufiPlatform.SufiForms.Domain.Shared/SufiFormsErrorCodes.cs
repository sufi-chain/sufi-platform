namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// Business exception code constants for the SufiForms module.
/// All codes use namespace prefix <c>SufiForms:</c>.
/// </summary>
public static class SufiFormsErrorCodes
{
    public const string Namespace = "SufiForms";

    public const string FormDefinitionNotFound = Namespace + ":FormDefinitionNotFound";
    public const string FormDefinitionKeyAlreadyExists = Namespace + ":FormDefinitionKeyAlreadyExists";
    public const string FormDefinitionNotPublished = Namespace + ":FormDefinitionNotPublished";
    public const string FormDefinitionArchived = Namespace + ":FormDefinitionArchived";
    public const string FormDefinitionInactive = Namespace + ":FormDefinitionInactive";
    public const string FormNotOpenToPublic = Namespace + ":FormNotOpenToPublic";
    public const string FormDefinitionPublishRequiresFields = Namespace + ":FormDefinitionPublishRequiresFields";
    public const string FormDefinitionFieldNameConflict = Namespace + ":FormDefinitionFieldNameConflict";
    public const string FormDefinitionPageKeyConflict = Namespace + ":FormDefinitionPageKeyConflict";
    public const string FormBranchRuleInvalid = Namespace + ":FormBranchRuleInvalid";

    public const string FormRecordNotFound = Namespace + ":FormRecordNotFound";
    public const string FormRecordValuesInvalid = Namespace + ":FormRecordValuesInvalid";
    public const string FormRecordRequiredFieldMissing = Namespace + ":FormRecordRequiredFieldMissing";
    public const string FormRecordFieldTypeMismatch = Namespace + ":FormRecordFieldTypeMismatch";
    public const string FormChatIntakeAnswerRejected = Namespace + ":FormChatIntakeAnswerRejected";

    public const string FormDataJobNotFound = Namespace + ":FormDataJobNotFound";
    public const string FormDataJobAlreadyRunning = Namespace + ":FormDataJobAlreadyRunning";
    public const string FormDataJobCannotCancel = Namespace + ":FormDataJobCannotCancel";
    public const string FormDataJobResultNotFound = Namespace + ":FormDataJobResultNotFound";

    public const string QueryFilterOnNonIndexableField = Namespace + ":QueryFilterOnNonIndexableField";
    public const string QuerySortOnNonIndexableField = Namespace + ":QuerySortOnNonIndexableField";
    public const string QueryUnknownField = Namespace + ":QueryUnknownField";
    public const string QueryOperatorNotSupported = Namespace + ":QueryOperatorNotSupported";

    public const string ImportFileNotFound = Namespace + ":ImportFileNotFound";
    public const string ImportFileSizeExceeded = Namespace + ":ImportFileSizeExceeded";
    public const string ExportRowLimitExceeded = Namespace + ":ExportRowLimitExceeded";
    public const string MaxFormsReached = Namespace + ":MaxFormsReached";

    public const string AgentFillDisabled = Namespace + ":AgentFillDisabled";
    public const string AgentFillSessionNotFound = Namespace + ":AgentFillSessionNotFound";
    public const string AgentFillFieldUnknown = Namespace + ":AgentFillFieldUnknown";
    public const string AgentFillAwaitingUser = Namespace + ":AgentFillAwaitingUser";
    public const string AgentFillNotWaiting = Namespace + ":AgentFillNotWaiting";
    public const string AgentFillAnswerRejected = Namespace + ":AgentFillAnswerRejected";
    public const string AgentFillPausedForApproval = Namespace + ":AgentFillPausedForApproval";
    public const string HooshvareUnavailable = Namespace + ":HooshvareUnavailable";
}
