using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public interface IChatAiWorkspaceProvider
{
    Task<bool> IsIntegrationReadyAsync();

    Task<bool> IsHealthyAsync(string workspaceName);

    Task<bool> IsHealthyAsync(Guid workspaceId);
}

public class NullChatAiWorkspaceProvider : IChatAiWorkspaceProvider, ITransientDependency
{
    public virtual Task<bool> IsIntegrationReadyAsync()
    {
        return Task.FromResult(false);
    }

    public virtual Task<bool> IsHealthyAsync(string workspaceName)
    {
        return Task.FromResult(false);
    }

    public virtual Task<bool> IsHealthyAsync(Guid workspaceId)
    {
        return Task.FromResult(false);
    }
}
