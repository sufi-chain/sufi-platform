using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application.RAG;

public class KBProjectAIWorkspaceResolver : IKBProjectAIWorkspaceResolver, ITransientDependency
{
    private readonly IHelpDeskAiWorkspaceResolver _workspaceResolver;

    public KBProjectAIWorkspaceResolver(IHelpDeskAiWorkspaceResolver workspaceResolver)
    {
        _workspaceResolver = workspaceResolver;
    }

    public virtual async Task<KBResolvedAIWorkspace?> ResolveRagWorkspaceAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var binding = await _workspaceResolver.ResolveAsync(
            projectId,
            HelpDeskAiWorkspacePurpose.RagIndexing,
            cancellationToken);

        return !binding.IsReady || binding.WorkspaceId == Guid.Empty
            ? null
            : new KBResolvedAIWorkspace
            {
                WorkspaceId = binding.WorkspaceId,
                HooshvareId = binding.HooshvareId,
                HooshvareName = binding.HooshvareName,
                WorkspaceName = binding.WorkspaceName,
                Purpose = KnowledgeBaseConsts.RagWorkspacePurpose
            };
    }

    public virtual async Task<string?> ResolveRagWorkspaceNameAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return (await ResolveRagWorkspaceAsync(projectId, cancellationToken))?.WorkspaceName;
    }
}
