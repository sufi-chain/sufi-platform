using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiWorks.Ai;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Permissions;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.RAG;

using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Repositories;

using SufiChain.SufiPlatform.SufiWorks.Projects;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.Application.Services;

using Volo.Abp;



namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Ai;



[Authorize(KnowledgeBasePermissions.Projects.Default)]

public class HelpDeskRagProjectCatalogIntegrationService :

    SufiApplicationService,

    IHelpDeskRagProjectCatalogIntegrationService

{

    private readonly IHelpDeskProjectRepository _projectRepository;

    private readonly IProjectAiWorkspaceAssignmentRepository _assignmentRepository;

    private readonly IKBArticleRepository _articleRepository;

    private readonly IHooshvareCatalogAppService _hooshvareCatalogAppService;

    private readonly IKBProjectAIWorkspaceResolver _workspaceResolver;

    private readonly ISufiAIWorkspaceCatalog _workspaceCatalog;

    private readonly IHooshvareRagProjectBindingRepository _ragProjectBindingRepository;



    public HelpDeskRagProjectCatalogIntegrationService(

        IHelpDeskProjectRepository projectRepository,

        IProjectAiWorkspaceAssignmentRepository assignmentRepository,

        IKBArticleRepository articleRepository,

        IHooshvareCatalogAppService hooshvareCatalogAppService,

        IKBProjectAIWorkspaceResolver workspaceResolver,

        ISufiAIWorkspaceCatalog workspaceCatalog,

        IHooshvareRagProjectBindingRepository ragProjectBindingRepository)

    {

        _projectRepository = projectRepository;

        _assignmentRepository = assignmentRepository;

        _articleRepository = articleRepository;

        _hooshvareCatalogAppService = hooshvareCatalogAppService;

        _workspaceResolver = workspaceResolver;

        _workspaceCatalog = workspaceCatalog;

        _ragProjectBindingRepository = ragProjectBindingRepository;

    }



    public virtual async Task<List<HelpDeskRagProjectDto>> GetProjectsAsync(

        Guid hooshvareId,

        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)

    {

        await EnsureSupportedSourceAsync(sourceName);

        await EnsureHooshvareExistsAsync(hooshvareId);



        var projects = await _projectRepository.GetListAsync();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);

        var result = new List<HelpDeskRagProjectDto>(projects.Count);



        var boundProjectIds = (await _ragProjectBindingRepository.GetListByHooshvareAsync(hooshvareId, sourceName))

            .Select(binding => binding.ProjectId)

            .ToHashSet();



        foreach (var project in projects.Where(project => scope.Allows(project.Id)).OrderBy(x => x.Name))

        {

            var dto = await MapProjectAsync(project, sourceName);

            dto.IsBoundToHooshvare = boundProjectIds.Contains(project.Id);

            result.Add(dto);

        }



        return result;

    }



    public virtual async Task<List<HelpDeskRagProjectDto>> GetCatalogAsync(

        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)

    {

        await EnsureSupportedSourceAsync(sourceName);



        var projects = await _projectRepository.GetListAsync();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);

        var result = new List<HelpDeskRagProjectDto>(projects.Count);

        foreach (var project in projects.Where(project => scope.Allows(project.Id)).OrderBy(x => x.Name))

        {

            var dto = await MapProjectAsync(project, sourceName);

            dto.IsBoundToHooshvare = false;

            result.Add(dto);

        }



        return result;

    }



    public virtual async Task<ValidateHelpDeskRagProjectsResultDto> ValidateAsync(

        Guid hooshvareId,

        List<Guid> projectIds,

        string sourceName = HelpDeskRagSourceNames.KnowledgeBase)

    {

        await EnsureSupportedSourceAsync(sourceName);

        await EnsureHooshvareExistsAsync(hooshvareId);



        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var result = new ValidateHelpDeskRagProjectsResultDto();

        foreach (var projectId in projectIds.Distinct())

        {

            var project = await _projectRepository.FindAsync(projectId);

            if (project == null || project.IsDeleted || !scope.Allows(project.Id))

            {

                result.InvalidProjects.Add(new HelpDeskRagProjectValidationDto

                {

                    ProjectId = projectId,

                    SourceName = sourceName,

                    Code = "ProjectNotFound",

                    Message = $"HelpDesk project '{projectId:D}' was not found."

                });

                continue;

            }



            if (!project.IsActive)

            {

                result.InvalidProjects.Add(new HelpDeskRagProjectValidationDto

                {

                    ProjectId = projectId,

                    SourceName = sourceName,

                    Code = "ProjectInactive",

                    Message = $"HelpDesk project '{project.Name}' is inactive."

                });

                continue;

            }



            result.ValidProjectIds.Add(projectId);

        }



        return result;

    }



    protected virtual async Task<HelpDeskRagProjectDto> MapProjectAsync(
        HelpDeskProject project,
        string sourceName)
    {
        try
        {
            return await MapProjectCoreAsync(project, sourceName);
        }
        catch (Exception exception)
        {
            try
            {
                Logger.LogWarning(
                    exception,
                    "Unable to map HelpDesk RAG project. ProjectId={ProjectId}",
                    project.Id);
            }
            catch (Exception)
            {
                // A logging failure must not drop the project from the editor catalog.
            }

            return new HelpDeskRagProjectDto
            {
                Id = project.Id,
                Name = project.Name,
                Slug = project.Slug,
                IsActive = project.IsActive,
                SourceName = sourceName,
                IsRagReady = false,
                ReadinessMessage = "This project could not be checked."
            };
        }
    }

    protected virtual async Task<HelpDeskRagProjectDto> MapProjectCoreAsync(

        HelpDeskProject project,

        string sourceName)

    {

        var assignment = await _assignmentRepository.FindAsync(

            project.Id,

            HelpDeskAiWorkspacePurpose.RagIndexing);



        Guid? workspaceId = null;

        string? workspaceName = null;

        if (assignment != null)

        {

            var resolvedWorkspace = await _workspaceResolver.ResolveRagWorkspaceAsync(project.Id);

            if (resolvedWorkspace != null && resolvedWorkspace.WorkspaceId != Guid.Empty)

            {

                workspaceId = resolvedWorkspace.WorkspaceId;

                var workspace = await _workspaceCatalog.FindByIdAsync(resolvedWorkspace.WorkspaceId);

                workspaceName = string.IsNullOrWhiteSpace(workspace?.Name)

                    ? resolvedWorkspace.WorkspaceName

                    : workspace!.Name;

            }

        }



        var publishedArticles = await _articleRepository.GetPublishedListAsync(

            project.Id,

            includeDetails: false);

        var indexedCount = publishedArticles.LongCount(x => x.IsIndexed);

        var hasPublishedArticles = publishedArticles.Count > 0;

        var isReady = project.IsActive

            && assignment != null

            && hasPublishedArticles

            && indexedCount == publishedArticles.Count;



        return new HelpDeskRagProjectDto

        {

            Id = project.Id,

            Name = project.Name,

            Slug = project.Slug,

            IsActive = project.IsActive,

            SourceName = sourceName,

            IsRagReady = isReady,

            HasRagIndexingAssignment = assignment != null,

            RagIndexingHooshvareId = assignment?.HooshvareId,

            RagIndexingWorkspaceId = workspaceId,

            RagIndexingWorkspaceName = workspaceName,

            ReadinessMessage = ResolveReadinessMessage(

                project,

                assignment != null,

                hasPublishedArticles,

                indexedCount,

                publishedArticles.Count)

        };

    }



    protected virtual string? ResolveReadinessMessage(

        HelpDeskProject project,

        bool hasAssignment,

        bool hasPublishedArticles,

        long indexedCount,

        int publishedCount)

    {

        if (!project.IsActive)

        {

            return "Project is inactive.";

        }



        if (!hasAssignment)

        {

            return "RAG indexing assignment is not configured.";

        }



        if (!hasPublishedArticles)

        {

            return "The project has no published knowledge-base articles.";

        }



        return indexedCount == publishedCount

            ? null

            : $"{indexedCount} of {publishedCount} published articles are indexed.";

    }



    protected virtual Task EnsureSupportedSourceAsync(string sourceName)

    {

        if (!string.Equals(

                sourceName,

                HelpDeskRagSourceNames.KnowledgeBase,

                StringComparison.OrdinalIgnoreCase))

        {

            throw new BusinessException(KnowledgeBaseErrorCodes.UnsupportedRagSource)

                .WithData("SourceName", sourceName);

        }



        return Task.CompletedTask;

    }



    protected virtual async Task EnsureHooshvareExistsAsync(Guid hooshvareId)

    {

        if (hooshvareId == Guid.Empty)

        {

            throw new BusinessException(KnowledgeBaseErrorCodes.HooshvareRequired);

        }



        await _hooshvareCatalogAppService.FindExistingAsync(hooshvareId);

    }

}

