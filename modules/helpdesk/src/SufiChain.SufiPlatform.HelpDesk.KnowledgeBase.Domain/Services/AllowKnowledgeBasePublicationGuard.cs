namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;

/// <summary>
/// Used when no application guard is registered (domain tests and direct construction).
/// The application module replaces it with the guard that also rejects an agent turn.
/// </summary>
public class AllowKnowledgeBasePublicationGuard : IKnowledgeBasePublicationGuard
{
    public static AllowKnowledgeBasePublicationGuard Instance { get; } = new();

    public bool IsAutomated => KnowledgeBasePublicationAmbient.IsAutomated;

    public void EnsureHumanCanChangePublication()
    {
        if (!IsAutomated)
        {
            return;
        }

        throw new BusinessException(KnowledgeBaseErrorCodes.AutomatedPublishForbidden);
    }
}
