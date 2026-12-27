using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Options;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ai;

public class HelpDeskAiWorkspaceResolver : IHelpDeskAiWorkspaceResolver, ITransientDependency
{
    protected IProjectAiWorkspaceAssignmentRepository AssignmentRepository { get; }
    protected IDistributedCache<HelpDeskProjectAiWorkspaceAssignmentCacheItem> Cache { get; }
    protected IHelpDeskOptionsProvider OptionsProvider { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IHooshvareDefinitionRepository? HooshvareDefinitionRepository { get; }
    protected HooshvareBusinessLocalizationService? BusinessLocalization { get; }
    protected HelpDeskAiBindingEnricher BindingEnricher { get; }
    protected ILogger<HelpDeskAiWorkspaceResolver> Logger { get; }

    public HelpDeskAiWorkspaceResolver(
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        IDistributedCache<HelpDeskProjectAiWorkspaceAssignmentCacheItem> cache,
        IHelpDeskOptionsProvider optionsProvider,
        ICurrentTenant currentTenant,
        IHooshvareDefinitionRepository hooshvareDefinitionRepository,
        HooshvareBusinessLocalizationService businessLocalization,
        HelpDeskAiBindingEnricher bindingEnricher,
        ILogger<HelpDeskAiWorkspaceResolver> logger)
    {
        AssignmentRepository = assignmentRepository;
        Cache = cache;
        OptionsProvider = optionsProvider;
        CurrentTenant = currentTenant;
        HooshvareDefinitionRepository = hooshvareDefinitionRepository;
        BusinessLocalization = businessLocalization;
        BindingEnricher = bindingEnricher;
        Logger = logger;
    }

    public HelpDeskAiWorkspaceResolver(
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        IDistributedCache<HelpDeskProjectAiWorkspaceAssignmentCacheItem> cache,
        IHelpDeskOptionsProvider optionsProvider,
        ICurrentTenant currentTenant,
        HelpDeskAiBindingEnricher bindingEnricher,
        IServiceProvider serviceProvider,
        ILogger<HelpDeskAiWorkspaceResolver> logger)
    {
        AssignmentRepository = assignmentRepository;
        Cache = cache;
        OptionsProvider = optionsProvider;
        CurrentTenant = currentTenant;
        BindingEnricher = bindingEnricher;
        Logger = logger;
        HooshvareDefinitionRepository = serviceProvider.GetService<IHooshvareDefinitionRepository>();
        BusinessLocalization = serviceProvider.GetService<HooshvareBusinessLocalizationService>();
    }

    public virtual async Task<HelpDeskAiBindingResultDto> ResolveAsync(
        Guid? projectId,
        HelpDeskAiWorkspacePurpose purpose,
        CancellationToken cancellationToken = default)
    {
        var result = new HelpDeskAiBindingResultDto
        {
            ProjectId = projectId,
            Purpose = purpose,
            Source = HelpDeskAiBindingSource.Missing,
            Readiness = HelpDeskAiBindingReadiness.MissingAssignment
        };

        if (projectId.HasValue)
        {
            var assignments = await Cache.GetOrAddAsync(
                HelpDeskProjectAiWorkspaceAssignmentCacheItem.CalculateCacheKey(CurrentTenant.Id, projectId.Value),
                async () => await CreateCacheItemAsync(projectId.Value, cancellationToken),
                token: cancellationToken);

            if (assignments.Assignments.TryGetValue(purpose, out var assignment))
            {
                result.Source = HelpDeskAiBindingSource.Project;
                return await FillFromAssignmentAsync(result, assignment, cancellationToken);
            }

            if (purpose != HelpDeskAiWorkspacePurpose.Default &&
                assignments.Assignments.TryGetValue(HelpDeskAiWorkspacePurpose.Default, out var defaultAssignment))
            {
                result.Source = HelpDeskAiBindingSource.ProjectDefault;
                return await FillFromAssignmentAsync(result, defaultAssignment, cancellationToken);
            }
        }

        var options = await OptionsProvider.GetAsync(cancellationToken);
        if (!options.DefaultAiHooshvareId.HasValue || options.DefaultAiHooshvareId == Guid.Empty)
        {
            return result;
        }

        result.Source = HelpDeskAiBindingSource.TenantDefault;
        result.AssignmentValue = options.DefaultAiHooshvareId.Value.ToString("D");
        return await FillFromDefaultHooshvareIdAsync(result, options.DefaultAiHooshvareId.Value, cancellationToken);
    }

    protected virtual async Task<HelpDeskProjectAiWorkspaceAssignmentCacheItem> CreateCacheItemAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var assignments = await AssignmentRepository.GetListByProjectAsync(projectId, cancellationToken);

        return new HelpDeskProjectAiWorkspaceAssignmentCacheItem
        {
            Assignments = assignments
                .GroupBy(x => x.Purpose)
                .ToDictionary(
                    x => x.Key,
                    x => HelpDeskAiAssignmentReferenceCacheItem.FromAssignment(x.OrderByDescending(y => y.Id).First()))
        };
    }

    protected virtual async Task<HelpDeskAiBindingResultDto> FillFromAssignmentAsync(
        HelpDeskAiBindingResultDto result,
        HelpDeskAiAssignmentReferenceCacheItem assignment,
        CancellationToken cancellationToken)
    {
        result.HooshvareId = assignment.HooshvareId;
        result.HooshvareName = assignment.HooshvareName;
        result.AssignmentValue = assignment.HooshvareId == Guid.Empty ? null : assignment.HooshvareId.ToString("D");

        if (assignment.HooshvareId == Guid.Empty)
        {
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
            return result;
        }

        if (HooshvareDefinitionRepository == null || BusinessLocalization == null)
        {
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
            return result;
        }

        try
        {
            var hooshvare = await HooshvareDefinitionRepository.GetAsync(assignment.HooshvareId, cancellationToken: cancellationToken);
            await BindingEnricher.EnrichFromHooshvareAsync(
                result,
                hooshvare.Id,
                BusinessLocalization.ResolveDisplayName(hooshvare),
                hooshvare.WorkspaceId,
                cancellationToken);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Failed to enrich HelpDesk AI assignment. ProjectId={ProjectId}, Purpose={Purpose}, HooshvareId={HooshvareId}",
                result.ProjectId,
                result.Purpose,
                assignment.HooshvareId);
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
        }

        return result;
    }

    protected virtual async Task<HelpDeskAiBindingResultDto> FillFromDefaultHooshvareIdAsync(
        HelpDeskAiBindingResultDto result,
        Guid hooshvareId,
        CancellationToken cancellationToken)
    {
        result.HooshvareId = hooshvareId;

        if (HooshvareDefinitionRepository == null || BusinessLocalization == null)
        {
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
            return result;
        }

        try
        {
            var hooshvare = await HooshvareDefinitionRepository.GetAsync(hooshvareId, cancellationToken: cancellationToken);
            await BindingEnricher.EnrichFromHooshvareAsync(
                result,
                hooshvare.Id,
                BusinessLocalization.ResolveDisplayName(hooshvare),
                hooshvare.WorkspaceId,
                cancellationToken);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(
                ex,
                "Failed to enrich HelpDesk tenant-default AI hooshvare. HooshvareId={HooshvareId}",
                hooshvareId);
            result.Readiness = HelpDeskAiBindingReadiness.MissingHooshvare;
        }

        return result;
    }
}
