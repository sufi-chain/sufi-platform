namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// Visitor-assistant quoting policy. Flip <see cref="HelpDeskConsts.VisitorAssistantQuotesPubliclyVisibleArticlesOnly"/>
/// to let the live-chat assistant quote articles an anonymous visitor cannot read.
/// </summary>
public static class HelpDeskVisitorAssistantQuoting
{
    public const string ProjectIdMetadataKey = "projectId";

    public static void Apply(IDictionary<string, string> filters, Guid? projectId = null)
    {
        if (HelpDeskConsts.VisitorAssistantQuotesPubliclyVisibleArticlesOnly)
        {
            filters["visibility"] = "Public";
            filters["status"] = "Published";
            filters[HelpDeskConsts.KnowledgeBasePublicMetadataKey] = "true";
        }

        // Project scope is part of the search request. A shared workspace must not
        // return another project's chunks, including when no project id was resolved.
        filters[ProjectIdMetadataKey] = (projectId ?? Guid.Empty).ToString("D");
    }
}
