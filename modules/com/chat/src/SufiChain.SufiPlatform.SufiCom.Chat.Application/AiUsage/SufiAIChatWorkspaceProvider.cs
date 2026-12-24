using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Lists framework AI workspaces for Chat settings and availability checks.
/// </summary>
public class SufiAIChatWorkspaceProvider : IChatAiWorkspaceProvider, ITransientDependency
{
    protected ISufiAIWorkspaceCatalog? WorkspaceCatalog { get; }

    public SufiAIChatWorkspaceProvider(ISufiAIWorkspaceCatalog workspaceCatalog)
    {
        WorkspaceCatalog = workspaceCatalog;
    }

    public SufiAIChatWorkspaceProvider(IServiceProvider serviceProvider)
    {
        WorkspaceCatalog = serviceProvider.GetService<ISufiAIWorkspaceCatalog>();
    }

    public virtual Task<bool> IsIntegrationReadyAsync()
    {
        return Task.FromResult(WorkspaceCatalog != null);
    }

    public virtual async Task<bool> IsHealthyAsync(string workspaceName)
    {
        if (WorkspaceCatalog is null || string.IsNullOrWhiteSpace(workspaceName))
        {
            return false;
        }

        var workspace = await WorkspaceCatalog.FindAsync(workspaceName.Trim());
        return workspace != null && IsHealthy(workspace);
    }

    public virtual async Task<bool> IsHealthyAsync(Guid workspaceId)
    {
        if (WorkspaceCatalog is null || workspaceId == Guid.Empty)
        {
            return false;
        }

        var workspace = await WorkspaceCatalog.FindByIdAsync(workspaceId);
        return workspace != null && IsHealthy(workspace);
    }

    protected static bool IsChatCapable(SufiAIWorkspaceDescriptor workspace)
    {
        return workspace.IsActive && workspace.Capabilities.Contains(SufiAICapability.Chat);
    }

    protected static bool IsHealthy(SufiAIWorkspaceDescriptor workspace)
    {
        return IsChatCapable(workspace) && workspace.IsReady;
    }
}
