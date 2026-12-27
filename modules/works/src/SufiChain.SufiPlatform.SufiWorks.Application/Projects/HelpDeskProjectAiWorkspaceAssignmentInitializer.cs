using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectAiWorkspaceAssignmentInitializer :
    DomainService,
    IHelpDeskProjectAiWorkspaceAssignmentInitializer
{
    private readonly IProjectAiWorkspaceAssignmentRepository _assignmentRepository;
    private readonly IProjectAiWorkspaceAssignmentCacheInvalidator _cacheInvalidator;
    private readonly IPlatformHooshvareResolver? _hooshvareResolver;
    private readonly IHooshvareRagProjectBindingRepository? _ragProjectBindingRepository;
    private readonly ILogger<HelpDeskProjectAiWorkspaceAssignmentInitializer> _logger;

    public HelpDeskProjectAiWorkspaceAssignmentInitializer(
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        IProjectAiWorkspaceAssignmentCacheInvalidator cacheInvalidator,
        IServiceProvider serviceProvider,
        ILogger<HelpDeskProjectAiWorkspaceAssignmentInitializer> logger)
    {
        _assignmentRepository = assignmentRepository;
        _cacheInvalidator = cacheInvalidator;
        _hooshvareResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
        _ragProjectBindingRepository = serviceProvider.GetService<IHooshvareRagProjectBindingRepository>();
        _logger = logger;
    }

    public virtual async Task EnsureDefaultAssignmentsAsync(
        Guid projectId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(projectId, nameof(projectId));

        if (_hooshvareResolver is null || _ragProjectBindingRepository is null)
        {
            return;
        }

        var hooshvareResolver = _hooshvareResolver;
        var createdAny = false;
        var assignedHooshvareIds = new HashSet<Guid>();

        foreach (var purpose in HelpDeskAiWorkspacePurposeHooshvareDefaults.AllPurposes)
        {
            var existing = await _assignmentRepository.FindAsync(projectId, purpose, cancellationToken);
            if (existing != null)
            {
                assignedHooshvareIds.Add(existing.HooshvareId);
                continue;
            }

            var hooshvareKey = HelpDeskAiWorkspacePurposeHooshvareDefaults.GetDefaultHooshvareKey(purpose);
            // Seed/assignment wiring: resolve by key even when DefaultEnabled=false.
            // Runtime invocation still goes through GetRuntimeDefinitionByKeyAsync (enabled + features).
            var hooshvare = await hooshvareResolver.FindDefinitionByKeyAsync(hooshvareKey, cancellationToken);
            if (hooshvare == null)
            {
                _logger.LogWarning(
                    "Skipping HelpDesk AI assignment for project {ProjectId}, purpose {Purpose}: hooshvare key {HooshvareKey} is not seeded yet ({ErrorCode}).",
                    projectId,
                    purpose,
                    hooshvareKey,
                    AIHooshvareErrorCodes.HooshvareNotFound);
                continue;
            }

            await _assignmentRepository.InsertAsync(
                new ProjectAiWorkspaceAssignment(
                    GuidGenerator.Create(),
                    projectId,
                    purpose,
                    hooshvare.Id,
                    hooshvare.DisplayName,
                    tenantId ?? CurrentTenant.Id),
                autoSave: true,
                cancellationToken);

            assignedHooshvareIds.Add(hooshvare.Id);
            createdAny = true;

            _logger.LogInformation(
                "Assigned hooshvare '{HooshvareId}' ({HooshvareName}) to project {ProjectId} for purpose {Purpose}.",
                hooshvare.Id,
                hooshvare.DisplayName,
                projectId,
                purpose);
        }

        await EnsureRagProjectBindingsAsync(projectId, assignedHooshvareIds, tenantId, cancellationToken);

        if (createdAny)
        {
            await _cacheInvalidator.InvalidateAsync(projectId);
        }
    }

    /// <summary>
    /// A workspace assignment says which hooshvare serves the project; the <see cref="HooshvareRagProjectBinding"/>
    /// is what authorizes that hooshvare to retrieve the project's KnowledgeBase vectors at runtime.
    /// Without the binding the runtime rejects the project (<c>SufiAIHooshvare:UnboundRagProject</c>), so the
    /// two are kept in step here. Bindings are never authorized by workspace-name equality.
    /// </summary>
    protected virtual async Task EnsureRagProjectBindingsAsync(
        Guid projectId,
        IReadOnlyCollection<Guid> hooshvareIds,
        Guid? tenantId,
        CancellationToken cancellationToken)
    {
        if (_ragProjectBindingRepository is null)
        {
            return;
        }

        var ragProjectBindingRepository = _ragProjectBindingRepository;
        foreach (var hooshvareId in hooshvareIds)
        {
            var binding = await ragProjectBindingRepository.FindAsync(
                hooshvareId,
                projectId,
                HelpDeskRagSourceNames.KnowledgeBase,
                cancellationToken: cancellationToken);
            if (binding != null)
            {
                continue;
            }

            await ragProjectBindingRepository.InsertAsync(
                new HooshvareRagProjectBinding(
                    GuidGenerator.Create(),
                    tenantId ?? CurrentTenant.Id,
                    hooshvareId,
                    projectId,
                    HelpDeskRagSourceNames.KnowledgeBase),
                autoSave: true,
                cancellationToken);

            _logger.LogInformation(
                "Bound hooshvare '{HooshvareId}' to HelpDesk project {ProjectId} for RAG source {SourceName}.",
                hooshvareId,
                projectId,
                HelpDeskRagSourceNames.KnowledgeBase);
            LazyServiceProvider.LazyGetService<IHooshvareRagProjectBindingListCache>()
                ?.Invalidate(tenantId ?? CurrentTenant.Id, hooshvareId);
        }
    }
}
