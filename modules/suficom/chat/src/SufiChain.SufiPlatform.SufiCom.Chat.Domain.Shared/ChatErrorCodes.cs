namespace SufiChain.SufiPlatform.SufiCom.Chat;

public static class ChatErrorCodes
{
    public const string SessionNotFound = "Chat:SessionNotFound";
    public const string ChannelNotFound = "Chat:ChannelNotFound";

    public const string QueueNotFound = "Chat:QueueNotFound";
    public const string ChannelDisabled = "Chat:ChannelDisabled";
    public const string ChannelHasNoQueue = "Chat:ChannelHasNoQueue";
    public const string ContactNotFound = "Chat:ContactNotFound";
    public const string SessionClosed = "Chat:SessionClosed";
    public const string MessageNotFound = "Chat:MessageNotFound";
    public const string ParticipantNotFound = "Chat:ParticipantNotFound";
    public const string ParticipantRequired = "Chat:ParticipantRequired";
    public const string InvalidParticipant = "Chat:InvalidParticipant";
    public const string DirectSessionRequiresTwoParticipants = "Chat:DirectSessionRequiresTwoParticipants";
    public const string GroupParticipantLimitExceeded = "Chat:GroupParticipantLimitExceeded";
    public const string UsageLimitExceeded = "Chat:UsageLimitExceeded";
    public const string InvalidAttachment = "Chat:InvalidAttachment";
    public const string AttachmentsDisabled = "Chat:AttachmentsDisabled";
    public const string LocationSharingDisabled = "Chat:LocationSharingDisabled";
    public const string VoiceMessagesDisabled = "Chat:VoiceMessagesDisabled";
    public const string TranscriptionFailed = "Chat:TranscriptionFailed";
    public const string TranscriptionUnavailable = "Chat:TranscriptionUnavailable";
    public const string VoiceTranscriptionRequiresAssistantSession = "Chat:VoiceTranscriptionRequiresAssistantSession";
    public const string MaxFilesPerMessageExceeded = "Chat:MaxFilesPerMessageExceeded";
    public const string MessageContentRequired = "Chat:MessageContentRequired";
    public const string AiUnavailable = "Chat:AiUnavailable";
    public const string AgentNeedsToolCallingModel = "Chat:AgentNeedsToolCallingModel";
    public const string AiTokenLimitExceeded = "Chat:AiTokenLimitExceeded";
    public const string InboxAssistantAccessDenied = "Chat:InboxAssistantAccessDenied";
    public const string InvalidInboxAssistantAccessRule = "Chat:InvalidInboxAssistantAccessRule";
    public const string ConnectorNotRegistered = "Chat:ConnectorNotRegistered";
    public const string ConnectorExternalThreadIdRequired = "Chat:ConnectorExternalThreadIdRequired";
    public const string ConnectorExternalMessageIdRequired = "Chat:ConnectorExternalMessageIdRequired";
    public const string InboundIngestLockUnavailable = "Chat:InboundIngestLockUnavailable";
    public const string QuestionCardAlreadyAnswered = "Chat:QuestionCardAlreadyAnswered";
    public const string CustomAnswerNotAllowed = "Chat:CustomAnswerNotAllowed";
    public const string UnknownQuickReply = "Chat:UnknownQuickReply";
}
