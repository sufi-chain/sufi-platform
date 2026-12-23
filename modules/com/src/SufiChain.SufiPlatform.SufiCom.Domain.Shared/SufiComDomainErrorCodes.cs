namespace SufiChain.SufiPlatform.SufiCom;

public static class SufiComDomainErrorCodes
{
    public const string Namespace = "SufiCom";
    
    // Provider Configuration
    public const string ProviderNotFound = Namespace + ":ProviderNotFound";
    public const string ProviderNotConfigured = Namespace + ":ProviderNotConfigured";
    public const string NoProviderConfigured = Namespace + ":NoProviderConfigured";
    public const string ProviderTestFailed = Namespace + ":ProviderTestFailed";
    public const string InvalidProviderConfiguration = Namespace + ":InvalidProviderConfiguration";
    public const string ProviderNotInstalled = Namespace + ":ProviderNotInstalled";
    public const string OtpProviderNotInstalled = Namespace + ":OtpProviderNotInstalled";
    public const string ProviderSendFailed = Namespace + ":ProviderSendFailed";
    public const string AllProvidersFailed = Namespace + ":AllProvidersFailed";
    public const string OtpRouteNotConfigured = Namespace + ":OtpRouteNotConfigured";
    public const string ConfiguredProviderMissing = Namespace + ":ConfiguredProviderMissing";
    
    // Template
    public const string TemplateNotFound = Namespace + ":TemplateNotFound";
    public const string MessageNotFound = Namespace + ":MessageNotFound";
    public const string TemplateKeyAlreadyExists = Namespace + ":TemplateKeyAlreadyExists";
    public const string TemplateAlreadyExists = Namespace + ":TemplateAlreadyExists";
    public const string SystemTemplateCannotBeModified = Namespace + ":SystemTemplateCannotBeModified";
    public const string CannotModifySystemTemplate = Namespace + ":CannotModifySystemTemplate";
    public const string TemplateRenderingFailed = Namespace + ":TemplateRenderingFailed";
    public const string TemplateParseFailed = Namespace + ":TemplateParseFailed";
    public const string MissingRequiredVariable = Namespace + ":MissingRequiredVariable";
    public const string TemplateVariableMissing = Namespace + ":TemplateVariableMissing";
    public const string InvalidTemplateKey = Namespace + ":InvalidTemplateKey";
    public const string UnauthorizedLogAccess = Namespace + ":UnauthorizedLogAccess";
    public const string UnsupportedMessageType = Namespace + ":UnsupportedMessageType";
    public const string InvalidAuditStateTransition = Namespace + ":InvalidAuditStateTransition";

    public const string FeatureDisabled = Namespace + ":FeatureDisabled";
    public const string EmailChannelDisabled = Namespace + ":EmailChannelDisabled";
    public const string InvalidEmailChannelConfiguration = Namespace + ":InvalidEmailChannelConfiguration";
    public const string SmsChannelDisabled = Namespace + ":SmsChannelDisabled";
    public const string VoiceChannelDisabled = Namespace + ":VoiceChannelDisabled";

    // Telegram user-account connections
    public const string TelegramConnectionNotFound = Namespace + ":TelegramConnectionNotFound";
    public const string TelegramConnectionDisabled = Namespace + ":TelegramConnectionDisabled";
    public const string TelegramConnectionNotReady = Namespace + ":TelegramConnectionNotReady";
    public const string InvalidTelegramAuthStateTransition = Namespace + ":InvalidTelegramAuthStateTransition";
    public const string TelegramDefaultOutboundConflict = Namespace + ":TelegramDefaultOutboundConflict";
    public const string TelegramGatewayUnavailable = Namespace + ":TelegramGatewayUnavailable";
    /// <summary>COM-18: same tenant, display name and phone cannot be added twice (no unique index yet).</summary>
    public const string TelegramConnectionDuplicate = Namespace + ":TelegramConnectionDuplicate";

    public const string TelegramSpamRestricted = Namespace + ":TelegramSpamRestricted";
    public const string TelegramRateLimited = Namespace + ":TelegramRateLimited";
    public const string TelegramFirstContactCapReached = Namespace + ":TelegramFirstContactCapReached";
    public const string TelegramBurstPaused = Namespace + ":TelegramBurstPaused";

    public const string ExternalAccountAlreadyBound = Namespace + ":ExternalAccountAlreadyBound";

    public const string ExternalAccountNotFound = Namespace + ":ExternalAccountNotFound";

    public const string TelegramBotNotFound = Namespace + ":TelegramBotNotFound";

    public const string TelegramBotTokenRequired = Namespace + ":TelegramBotTokenRequired";

    public const string TelegramBotRejected = Namespace + ":TelegramBotRejected";

    public const string ChannelNotFound = Namespace + ":ChannelNotFound";

    public const string OwningTeamNotFound = Namespace + ":OwningTeamNotFound";

    public const string DefaultQueueNotFound = Namespace + ":DefaultQueueNotFound";

    public const string ChannelBotNotFound = Namespace + ":ChannelBotNotFound";
}
