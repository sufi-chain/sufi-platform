using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;

/// <summary>
/// Points hooshvare RAG searches for the KnowledgeBase source at the project's RagIndexing workspace.
/// No authorization happens here (the runtime already validated the <c>HooshvareRagProjectBinding</c>);
/// this only makes sure the search hits the workspace where the KB articles were embedded.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IHooshvareRagIndexingWorkspaceResolver))]
public class HelpDeskHooshvareRagIndexingWorkspaceResolver : IHooshvareRagIndexingWorkspaceResolver, ITransientDependency
{
    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;
    private readonly ISufiAIWorkspaceCatalog _workspaceCatalog;
    private readonly ILogger<HelpDeskHooshvareRagIndexingWorkspaceResolver> _logger;

    public HelpDeskHooshvareRagIndexingWorkspaceResolver(
        IKBProjectAIWorkspaceResolver workspaceResolver,
        ISufiAIWorkspaceCatalog workspaceCatalog,
        ILogger<HelpDeskHooshvareRagIndexingWorkspaceResolver> logger)
    {
        _workspaceResolver = workspaceResolver;
        _workspaceCatalog = workspaceCatalog;
        _logger = logger;
    }

    public virtual async Task<HooshvareRagIndexingWorkspace?> ResolveAsync(
        Guid projectId,
        string sourceName,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(sourceName, KBArticleDocumentSource.Name, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var assignment = await _workspaceResolver.ResolveRagWorkspaceAsync(projectId, cancellationToken);
        if (assignment == null || assignment.WorkspaceId == Guid.Empty)
        {
            _logger.LogWarning(
                "HelpDesk project has no RagIndexing workspace assignment. ProjectId={ProjectId}",
                projectId);
            return null;
        }

        var workspace = await _workspaceCatalog.FindByIdAsync(assignment.WorkspaceId, cancellationToken);
        if (workspace == null || !workspace.IsReady || string.IsNullOrWhiteSpace(workspace.Name))
        {
            _logger.LogWarning(
                "HelpDesk RagIndexing workspace is missing or not ready. ProjectId={ProjectId}, WorkspaceId={WorkspaceId}",
                projectId,
                assignment.WorkspaceId);
            return null;
        }

        return new HooshvareRagIndexingWorkspace
        {
            ProjectId = projectId,
            SourceName = KBArticleDocumentSource.Name,
            WorkspaceId = workspace.Id,
            WorkspaceName = workspace.Name,
            IndexingHooshvareId = assignment.HooshvareId
        };
    }
}
