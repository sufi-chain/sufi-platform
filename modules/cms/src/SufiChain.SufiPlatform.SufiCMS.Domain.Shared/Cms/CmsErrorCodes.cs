namespace SufiChain.SufiPlatform.SufiCMS;

public static class CMSErrorCodes
{
    public const string Namespace = "CMS";

    public const string PageNotFound = Namespace + ":PageNotFound";
    public const string PageSlugAlreadyExists = Namespace + ":PageSlugAlreadyExists";
    public const string PageVariantNotFound = Namespace + ":PageVariantNotFound";
    public const string PageLockedByAnotherUser = Namespace + ":PageLockedByAnotherUser";
    public const string PageKindNotSupported = Namespace + ":PageKindNotSupported";
    public const string ScriptPermissionRequired = Namespace + ":ScriptPermissionRequired";
    public const string PublishPermissionRequired = Namespace + ":PublishPermissionRequired";
    public const string SectionNotFound = Namespace + ":SectionNotFound";
    public const string ElementNotFound = Namespace + ":ElementNotFound";
    public const string RevisionNotFound = Namespace + ":RevisionNotFound";
    public const string MediaFileNotFound = Namespace + ":MediaFileNotFound";
    public const string MediaFileNotAllowed = Namespace + ":MediaFileNotAllowed";
    public const string CultureNotEnabled = Namespace + ":CultureNotEnabled";
    public const string StyleGuardRejected = Namespace + ":StyleGuardRejected";
    public const string PendingActionNotFound = Namespace + ":PendingActionNotFound";
    public const string PendingActionExpired = Namespace + ":PendingActionExpired";
    public const string PendingActionNotOwned = Namespace + ":PendingActionNotOwned";
    public const string PendingActionNotPending = Namespace + ":PendingActionNotPending";
    public const string PageLimitReached = Namespace + ":PageLimitReached";
    public const string CultureLimitReached = Namespace + ":CultureLimitReached";
    public const string AiQuotaExceeded = Namespace + ":AiQuotaExceeded";
    public const string AiCapabilityNotAvailable = Namespace + ":AiCapabilityNotAvailable";
    public const string ShareTokenInvalid = Namespace + ":ShareTokenInvalid";
    public const string WebhookUrlInvalid = Namespace + ":WebhookUrlInvalid";
    public const string ImportPackageInvalid = Namespace + ":ImportPackageInvalid";
    public const string RedirectRuleAlreadyExists = Namespace + ":RedirectRuleAlreadyExists";
    public const string EngagementDisabled = Namespace + ":EngagementDisabled";
    public const string CommentThreadClosed = Namespace + ":CommentThreadClosed";
    public const string CommentNotFound = Namespace + ":CommentNotFound";
    public const string PageDraftNotEmpty = Namespace + ":PageDraftNotEmpty";
    public const string ImportUrlInvalid = Namespace + ":ImportUrlInvalid";
    public const string HtmlSectionEmpty = Namespace + ":HtmlSectionEmpty";
    public const string HtmlSectionTooLarge = Namespace + ":HtmlSectionTooLarge";
    public const string HtmlSectionImportTimedOut = Namespace + ":HtmlSectionImportTimedOut";
    public const string PageStyleRequiresPage = Namespace + ":PageStyleRequiresPage";
    public const string PageStyleCssRequired = Namespace + ":PageStyleCssRequired";
    public const string PublicHostUnknown = Namespace + ":PublicHostUnknown";
    public const string CustomDomainDuplicate = Namespace + ":CustomDomainDuplicate";
    public const string CustomDomainReserved = Namespace + ":CustomDomainReserved";
    public const string CustomDomainInvalid = Namespace + ":CustomDomainInvalid";
    public const string CustomDomainTxtMissing = Namespace + ":CustomDomainTxtMissing";
    public const string CustomDomainNotFound = Namespace + ":CustomDomainNotFound";
    public const string CustomDomainTenantRequired = Namespace + ":CustomDomainTenantRequired";
    public const string RobotsTxtTooLarge = Namespace + ":RobotsTxtTooLarge";
    public const string InvalidRating = Namespace + ":InvalidRating";
    public const string InvalidScheduleWindow = Namespace + ":InvalidScheduleWindow";
    public const string PageCannotUseItselfAsTemplate = Namespace + ":PageCannotUseItselfAsTemplate";
    public const string AnalyticsEventRequired = Namespace + ":AnalyticsEventRequired";
    public const string AnalyticsEventInvalid = Namespace + ":AnalyticsEventInvalid";
    public const string InvalidAnalyticsEventType = Namespace + ":InvalidAnalyticsEventType";
}
