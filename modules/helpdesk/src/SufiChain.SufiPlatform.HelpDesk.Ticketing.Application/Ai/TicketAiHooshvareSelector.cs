using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Ai;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

/// <summary>
/// Resolves the hooshvare for a ticket AI action. Agent Reply uses the project's Ticketing
/// workspace purpose, then the Agent Reply key. Every other key is resolved as requested.
/// </summary>
public class TicketAiHooshvareSelector : ITransientDependency
{
    private readonly IHelpDeskAiWorkspaceResolver _workspaceResolver;
    private readonly IPlatformHooshvareResolver? _hooshvareResolver;
    private readonly ILogger<TicketAiHooshvareSelector> _logger;

    public TicketAiHooshvareSelector(
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        IPlatformHooshvareResolver hooshvareResolver,
        ILogger<TicketAiHooshvareSelector> logger)
    {
        _workspaceResolver = workspaceResolver;
        _hooshvareResolver = hooshvareResolver;
        _logger = logger;
    }

    public TicketAiHooshvareSelector(IServiceProvider serviceProvider)
    {
        _workspaceResolver = serviceProvider.GetRequiredService<IHelpDeskAiWorkspaceResolver>();
        _hooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
        _logger = serviceProvider.GetRequiredService<ILogger<TicketAiHooshvareSelector>>();
    }

    public virtual async Task<TicketAiHooshvareSelection> SelectAsync(
        Guid? projectId,
        string fallbackKey,
        CancellationToken cancellationToken = default)
    {
        var agentReply = string.Equals(fallbackKey, HelpDeskAgentReplyHooshvareKeys.Key, StringComparison.Ordinal);
        HelpDeskAiBindingResultDto? binding = null;
        if (projectId is Guid id && id != Guid.Empty)
        {
            binding = await _workspaceResolver.ResolveAsync(
                id,
                HelpDeskAiWorkspacePurpose.Ticketing,
                cancellationToken);

            if (agentReply && binding.IsReady && binding.HooshvareId is Guid hooshvareId && hooshvareId != Guid.Empty)
            {
                _logger.LogDebug(
                    "Resolved ticket AI from the project Ticketing purpose. ProjectId={ProjectId} HooshvareId={HooshvareId} Source={Source} FallbackKey={FallbackKey}",
                    id,
                    hooshvareId,
                    binding.Source,
                    fallbackKey);
                return TicketAiHooshvareSelection.Ready(hooshvareId);
            }

            if (!agentReply)
            {
                _logger.LogDebug(
                    "Requested hooshvare key is not Agent Reply. Project Ticketing purpose is not used. ProjectId={ProjectId} FallbackKey={FallbackKey}",
                    id,
                    fallbackKey);
            }
            else
            {
                _logger.LogWarning(
                    "Project Ticketing purpose is not ready. Falling back to hooshvare key. ProjectId={ProjectId} Readiness={Readiness} Source={Source} FallbackKey={FallbackKey}",
                    id,
                    binding.Readiness,
                    binding.Source,
                    fallbackKey);
            }
        }

        var keyId = _hooshvareResolver == null
            ? Guid.Empty
            : await _hooshvareResolver.TryGetRuntimeIdByKeyAsync(fallbackKey, cancellationToken);
        if (keyId != Guid.Empty)
        {
            _logger.LogInformation(
                "Resolved ticket AI from hooshvare key. ProjectId={ProjectId} FallbackKey={FallbackKey} HooshvareId={HooshvareId}",
                projectId,
                fallbackKey,
                keyId);
            return TicketAiHooshvareSelection.Ready(keyId);
        }

        var reason = MapUnavailableReason(binding);
        _logger.LogWarning(
            "Ticket AI hooshvare is unavailable. ProjectId={ProjectId} FallbackKey={FallbackKey} Reason={Reason}",
            projectId,
            fallbackKey,
            reason);
        return TicketAiHooshvareSelection.Unavailable(reason);
    }

    protected virtual string MapUnavailableReason(HelpDeskAiBindingResultDto? binding)
    {
        if (binding == null)
        {
            return TicketingErrorCodes.AiHooshvareNotFound;
        }

        return binding.Readiness switch
        {
            HelpDeskAiBindingReadiness.MissingHooshvare => TicketingErrorCodes.AiMissingHooshvare,
            HelpDeskAiBindingReadiness.MissingWorkspace => TicketingErrorCodes.AiMissingWorkspace,
            HelpDeskAiBindingReadiness.MissingAssignment => TicketingErrorCodes.AiMissingAssignment,
            _ => TicketingErrorCodes.AiHooshvareNotFound
        };
    }
}
