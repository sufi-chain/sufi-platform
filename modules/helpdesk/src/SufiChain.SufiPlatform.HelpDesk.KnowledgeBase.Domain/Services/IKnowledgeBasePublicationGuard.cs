namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;

/// <summary>
/// Decides whether the current caller may publish or unpublish a knowledge base article.
/// </summary>
public interface IKnowledgeBasePublicationGuard
{
    /// <summary>True when this call is an agent, import, sync, or AI moderator.</summary>
    bool IsAutomated { get; }

    /// <summary>Throws when an automated caller tries to change publication.</summary>
    void EnsureHumanCanChangePublication();
}
