namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// The visitor assistant stores <c>knowledgeBasePublic</c> on each published article.
/// That metadata is rewritten when the public switch changes, and when an already-public project is activated or deactivated.
/// </summary>
public static class HelpDeskKnowledgeBaseIndexRefresh
{
    public static bool Required(bool wasActive, bool isActive, bool knowledgeBasePublicFlag, bool publicFlagChanged)
    {
        if (publicFlagChanged)
        {
            return true;
        }

        return knowledgeBasePublicFlag && wasActive != isActive;
    }
}
