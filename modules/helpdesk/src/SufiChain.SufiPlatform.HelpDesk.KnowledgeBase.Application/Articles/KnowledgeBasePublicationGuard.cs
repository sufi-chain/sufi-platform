using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Rejects publish and unpublish from an agent turn and from import, sync, or the article AI moderator.
/// </summary>
public class KnowledgeBasePublicationGuard : IKnowledgeBasePublicationGuard
{
    public bool IsAutomated =>
        KnowledgeBasePublicationAmbient.IsAutomated || AgentCallAmbient.Current != null;

    public void EnsureHumanCanChangePublication()
    {
        if (!IsAutomated)
        {
            return;
        }

        throw new BusinessException(KnowledgeBaseErrorCodes.AutomatedPublishForbidden);
    }
}
