using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ai;

/// <summary>
/// Resolves a workspace id to its runtime AI binding (name for provider calls).
/// Used at the AI framework boundary only — product code should store and pass ids.
/// </summary>
public interface IHelpDeskAiWorkspaceRuntimeResolver
{
    Task<HooshvareWorkspaceBinding?> TryResolveAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default);
}

public class HelpDeskAiWorkspaceRuntimeResolver : IHelpDeskAiWorkspaceRuntimeResolver, ITransientDependency
{
    protected IHooshvareWorkspaceResolver? WorkspaceResolver { get; }
    protected ILogger<HelpDeskAiWorkspaceRuntimeResolver> Logger { get; }

    public HelpDeskAiWorkspaceRuntimeResolver(
        IHooshvareWorkspaceResolver workspaceResolver,
        ILogger<HelpDeskAiWorkspaceRuntimeResolver> logger)
    {
        WorkspaceResolver = workspaceResolver;
        Logger = logger;
    }

    public HelpDeskAiWorkspaceRuntimeResolver(
        IServiceProvider serviceProvider,
        ILogger<HelpDeskAiWorkspaceRuntimeResolver> logger)
    {
        WorkspaceResolver = serviceProvider.GetService<IHooshvareWorkspaceResolver>();
        Logger = logger;
    }

    public virtual async Task<HooshvareWorkspaceBinding?> TryResolveAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        if (workspaceId == Guid.Empty)
        {
            Logger.LogDebug("Runtime workspace resolution skipped because workspace id is empty.");
            return null;
        }

        if (WorkspaceResolver == null)
        {
            return null;
        }

        try
        {
            Logger.LogDebug(
                "Resolving runtime workspace. WorkspaceId={WorkspaceId}",
                workspaceId);
            var binding = await WorkspaceResolver.ResolveAsync(workspaceId, cancellationToken);
            Logger.LogDebug(
                "Resolved runtime workspace. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, IsActive={IsActive}, IsReady={IsReady}",
                binding.WorkspaceId,
                binding.WorkspaceName,
                binding.IsActive,
                binding.IsReady);
            return binding.IsReady ? binding : null;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Failed to resolve runtime workspace. WorkspaceId={WorkspaceId}",
                workspaceId);
            return null;
        }
    }
}
