namespace SufiChain.SufiPlatform.HelpDesk;

public static class HelpDeskConsts
{
    public const string ModuleName = "HelpDesk";
    public const int MaxProjectNameLength = 128;
    public const int MaxProjectSlugLength = 64;
    public const int MinProjectKeyLength = 2;
    public const int MaxProjectKeyLength = 10;
    public const string ProjectFolderSegment = "Projects";

    /// <summary>Tenant ticket prefix used when a project has no key. Matches the ticketing default.</summary>
    public const string DefaultTicketNumberPrefix = "HD-";
    public const int MaxLanguageCodeLength = 16;
    public const int MaxLanguageDisplayNameLength = 64;
    public const int MaxLanguagesJsonLength = 4000;
    public const int MaxWorkspaceNameLength = 128;

    public const string ProjectDefaultLanguagePropertyName = "DefaultLanguage";
    public const string ProjectLanguagesPropertyName = "Languages";
    public const string ProjectIsKnowledgeBasePublicPropertyName = "IsKnowledgeBasePublic";

    /// <summary>
    /// Used when the flag is missing. Existing projects stay private. Flip this single constant to change that fallback.
    /// </summary>
    public const bool DefaultIsKnowledgeBasePublic = false;

    /// <summary>
    /// Chunk metadata written from <c>HelpDeskProjectKnowledgeBaseExtensions.IsPublicKnowledgeBase</c>.
    /// </summary>
    public const string KnowledgeBasePublicMetadataKey = "knowledgeBasePublic";

    /// <summary>
    /// When true, the visitor live-chat assistant may quote only articles anonymous visitors can read.
    /// Set this to false to also quote internal published articles. The visitor hooshvare applies it on each turn.
    /// </summary>
    public static readonly bool VisitorAssistantQuotesPubliclyVisibleArticlesOnly = true;

    public const string AttachmentStructureKey = "HelpDeskAttachments";

    /// <summary>Private file structure for ticket comment attachments. Not anonymously readable.</summary>
    public const string TicketAttachmentStructureKey = "HelpDeskTicketAttachments";

    /// <summary>Entity type stored on a ticket comment attachment file row.</summary>
    public const string TicketCommentAttachmentEntityType = "SufiHelpDesk.TicketComment";

    /// <summary>Entity type stored when SufiBot saves a file onto a HelpDesk project.</summary>
    public const string ProjectAttachmentEntityType = "HelpDeskProject";

    public const string TicketCommentAttachmentFolderSegment = "TicketCommentAttachments";
    public const string ArticleAttachmentFolderSegment = "KBArticleAttachments";

    /// <summary>Legacy public folder. New ticket uploads use <see cref="TicketAttachmentFolderPath"/>.</summary>
    public const string TicketCommentAttachmentFolderPath = "/" + AttachmentStructureKey + "/" + TicketCommentAttachmentFolderSegment;

    /// <summary>Private folder path for ticket comment attachments.</summary>
    public const string TicketAttachmentFolderPath = "/" + TicketAttachmentStructureKey + "/" + TicketCommentAttachmentFolderSegment;
    public const string ArticleAttachmentFolderPath = "/" + AttachmentStructureKey + "/" + ArticleAttachmentFolderSegment;

    public static string ProjectTicketFolderPath(string key) =>
        "/" + TicketAttachmentStructureKey + "/" + ProjectFolderSegment + "/" + key;

    public static string ProjectArticleFolderPath(string key) =>
        "/" + AttachmentStructureKey + "/" + ProjectFolderSegment + "/" + key;

    public static string TicketFolderForProject(string? key) =>
        string.IsNullOrWhiteSpace(key)
            ? TicketAttachmentFolderPath
            : ProjectTicketFolderPath(key.Trim().ToUpperInvariant());

    public static string ArticleFolderForProject(string? key) =>
        string.IsNullOrWhiteSpace(key)
            ? ArticleAttachmentFolderPath
            : ProjectArticleFolderPath(key.Trim().ToUpperInvariant());
    public const string TicketCommentAttachmentFolderNameKey = "Structure:" + AttachmentStructureKey + ":Folder:" + TicketCommentAttachmentFolderSegment + ":DisplayName";
    public const string ArticleAttachmentFolderNameKey = "Structure:" + AttachmentStructureKey + ":Folder:" + ArticleAttachmentFolderSegment + ":DisplayName";
    public const string TicketCommentAttachmentFolderDescriptionKey = "Structure:" + AttachmentStructureKey + ":Folder:" + TicketCommentAttachmentFolderSegment + ":Description";
    public const string ArticleAttachmentFolderDescriptionKey = "Structure:" + AttachmentStructureKey + ":Folder:" + ArticleAttachmentFolderSegment + ":Description";
    public const string TicketAttachmentFolderNameKey = "Structure:" + TicketAttachmentStructureKey + ":Folder:" + TicketCommentAttachmentFolderSegment + ":DisplayName";
    public const string TicketAttachmentFolderDescriptionKey = "Structure:" + TicketAttachmentStructureKey + ":Folder:" + TicketCommentAttachmentFolderSegment + ":Description";
    public const string LegacyTicketCommentAttachmentStructureKey = TicketCommentAttachmentFolderSegment;
    public const string LegacyArticleAttachmentStructureKey = ArticleAttachmentFolderSegment;
}
