namespace SufiChain.SufiPlatform.SufiWorks.LiveChat;

public static class LiveChatErrorCodes
{
    public const string Namespace = "SufiChain.SufiPlatform.SufiWorks.LiveChat";

    public const string SessionNotFound = Namespace + ":SessionNotFound";
    public const string InboxNotFound = Namespace + ":InboxNotFound";
    public const string HandoffNotAllowed = Namespace + ":HandoffNotAllowed";
    public const string InvalidHandoffTransition = Namespace + ":InvalidHandoffTransition";
    public const string AiNotConfigured = Namespace + ":AiNotConfigured";
    public const string AiUnavailable = Namespace + ":AiUnavailable";
    public const string AiDenied = Namespace + ":AiDenied";
    public const string AnonymousNotAllowed = Namespace + ":AnonymousNotAllowed";
    public const string ContactRequired = Namespace + ":ContactRequired";
    public const string LanguageRequired = Namespace + ":LanguageRequired";
    public const string IntakeIncomplete = Namespace + ":IntakeIncomplete";
    public const string TicketIntakeRequired = Namespace + ":TicketIntakeRequired";
    public const string ContactNotFound = Namespace + ":ContactNotFound";
    public const string CrmBridgeUnavailable = Namespace + ":CrmBridgeUnavailable";
    public const string SessionAlreadyClosed = Namespace + ":SessionAlreadyClosed";
    public const string RatingNotAllowed = Namespace + ":RatingNotAllowed";
    public const string RatingOutOfRange = Namespace + ":RatingOutOfRange";
    public const string IntakeFormNotPublished = Namespace + ":IntakeFormNotPublished";
    public const string OperatorNotAvailable = Namespace + ":OperatorNotAvailable";
    public const string SlugRequired = Namespace + ":SlugRequired";
    public const string AllowedOriginInvalid = Namespace + ":AllowedOriginInvalid";
    public const string DefaultInboxNotSelectable = Namespace + ":DefaultInboxNotSelectable";
}
