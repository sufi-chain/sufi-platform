using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;

public class LiveChatInboxAiBindingResolver : ILiveChatInboxAiBindingResolver, ITransientDependency
{
    private readonly IHelpDeskAiWorkspaceResolver _workspaceResolver;
    private readonly IHooshvareDefinitionRepository? _hooshvareDefinitionRepository;
    private readonly HooshvareBusinessLocalizationService? _businessLocalization;
    private readonly HelpDeskAiBindingEnricher _bindingEnricher;
    private readonly ILogger<LiveChatInboxAiBindingResolver> _logger;

    public LiveChatInboxAiBindingResolver(
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        IHooshvareDefinitionRepository hooshvareDefinitionRepository,
        HooshvareBusinessLocalizationService businessLocalization,
        HelpDeskAiBindingEnricher bindingEnricher,
        ILogger<LiveChatInboxAiBindingResolver> logger)
    {
        _workspaceResolver = workspaceResolver;
        _hooshvareDefinitionRepository = hooshvareDefinitionRepository;
        _businessLocalization = businessLocalization;
        _bindingEnricher = bindingEnricher;
        _logger = logger;
    }

    public LiveChatInboxAiBindingResolver(
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        HelpDeskAiBindingEnricher bindingEnricher,
        IServiceProvider serviceProvider,
        ILogger<LiveChatInboxAiBindingResolver> logger)
    {
        _workspaceResolver = workspaceResolver;
        _bindingEnricher = bindingEnricher;
        _logger = logger;
        _hooshvareDefinitionRepository = serviceProvider.GetService<IHooshvareDefinitionRepository>();
        _businessLocalization = serviceProvider.GetService<HooshvareBusinessLocalizationService>();
    }

    public virtual async Task<HelpDeskAiBindingResultDto> ResolveAsync(
        Guid projectId,
        Guid? defaultAiHooshvareId,
        CancellationToken cancellationToken = default)
    {
        if (defaultAiHooshvareId is Guid hooshvareId && hooshvareId != Guid.Empty)
        {
            _logger.LogDebug(
                "Resolving LiveChat AI binding from inbox hooshvare. ProjectId={ProjectId}, HooshvareId={HooshvareId}",
                projectId,
                hooshvareId);
            return await ResolveFromHooshvareIdAsync(projectId, hooshvareId, cancellationToken);
        }

        _logger.LogDebug(
            "Resolving LiveChat AI binding from project purpose assignment. ProjectId={ProjectId}, Purpose={Purpose}",
            projectId,
            HelpDeskAiWorkspacePurpose.LiveChat);

        return await _workspaceResolver.ResolveAsync(
            projectId,
            HelpDeskAiWorkspacePurpose.LiveChat,
            cancellationToken);
    }

    protected virtual async Task<HelpDeskAiBindingResultDto> ResolveFromHooshvareIdAsync(
        Guid projectId,
        Guid hooshvareId,
        CancellationToken cancellationToken)
    {
        var result = new HelpDeskAiBindingResultDto
        {
            ProjectId = projectId,
            Purpose = HelpDeskAiWorkspacePurpose.LiveChat,
            HooshvareId = hooshvareId,
            Source = HelpDeskAiBindingSource.Inbox,
            Readiness = HelpDeskAiBindingReadiness.MissingHooshvare
        };

        if (_hooshvareDefinitionRepository == null || _businessLocalization == null)
        {
            return result;
        }

        try
        {
            var hooshvare = await _hooshvareDefinitionRepository.GetAsync(hooshvareId, cancellationToken: cancellationToken);
            result.AssignmentValue = hooshvareId.ToString("D");
            await _bindingEnricher.EnrichFromHooshvareAsync(
                result,
                hooshvare.Id,
                _businessLocalization.ResolveDisplayName(hooshvare),
                hooshvare.WorkspaceId,
                cancellationToken);

            _logger.LogDebug(
                "Resolved LiveChat inbox hooshvare binding. ProjectId={ProjectId}, HooshvareId={HooshvareId}, WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, Readiness={Readiness}",
                projectId,
                hooshvareId,
                result.WorkspaceId,
                result.WorkspaceName,
                result.Readiness);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to resolve LiveChat inbox hooshvare binding. ProjectId={ProjectId}, HooshvareId={HooshvareId}",
                projectId,
                hooshvareId);
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
        }

        return result;
    }
}
