using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ai;

/// <summary>
/// Enriches HelpDesk AI binding DTOs from a hooshvare's workspace identifier.
/// Readiness is determined by workspace id and catalog state — never by a stored name string.
/// </summary>
public class HelpDeskAiBindingEnricher : ITransientDependency
{
    protected IHooshvareWorkspaceResolver? WorkspaceResolver { get; }
    protected ILogger<HelpDeskAiBindingEnricher> Logger { get; }

    public HelpDeskAiBindingEnricher(
        IHooshvareWorkspaceResolver workspaceResolver,
        ILogger<HelpDeskAiBindingEnricher> logger)
    {
        WorkspaceResolver = workspaceResolver;
        Logger = logger;
    }

    public HelpDeskAiBindingEnricher(
        IServiceProvider serviceProvider,
        ILogger<HelpDeskAiBindingEnricher> logger)
    {
        WorkspaceResolver = serviceProvider.GetService<IHooshvareWorkspaceResolver>();
        Logger = logger;
    }

    public virtual async Task EnrichFromHooshvareAsync(
        HelpDeskAiBindingResultDto result,
        Guid hooshvareId,
        string hooshvareName,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        result.HooshvareId = hooshvareId;
        result.HooshvareName = hooshvareName;
        result.WorkspaceId = workspaceId;
        result.WorkspaceName = string.Empty;

        if (workspaceId == Guid.Empty)
        {
            Logger.LogDebug(
                "HelpDesk AI binding missing workspace id. HooshvareId={HooshvareId}, HooshvareName={HooshvareName}",
                hooshvareId,
                hooshvareName);
            result.Readiness = HelpDeskAiBindingReadiness.MissingWorkspace;
            return;
        }

        if (WorkspaceResolver == null)
        {
            result.Readiness = HelpDeskAiBindingReadiness.MissingWorkspace;
            return;
        }

        try
        {
            Logger.LogDebug(
                "Resolving HelpDesk AI workspace binding. HooshvareId={HooshvareId}, HooshvareName={HooshvareName}, WorkspaceId={WorkspaceId}",
                hooshvareId,
                hooshvareName,
                workspaceId);

            var binding = await WorkspaceResolver.ResolveAsync(workspaceId, cancellationToken);
            result.WorkspaceName = binding.WorkspaceName;
            result.Readiness = binding.IsReady
                ? HelpDeskAiBindingReadiness.Ready
                : HelpDeskAiBindingReadiness.MissingWorkspace;

            Logger.LogDebug(
                "Resolved HelpDesk AI workspace binding. HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, IsActive={IsActive}, IsReady={IsReady}, Readiness={Readiness}",
                hooshvareId,
                binding.WorkspaceId,
                binding.WorkspaceName,
                binding.IsActive,
                binding.IsReady,
                result.Readiness);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Failed to resolve HelpDesk AI workspace binding. HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}",
                hooshvareId,
                workspaceId);
            result.Readiness = HelpDeskAiBindingReadiness.MissingWorkspace;
        }
    }
}
