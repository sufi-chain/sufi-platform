using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;

public class KBProjectAppService : SufiApplicationService, IKBProjectAppService
{
    private readonly IHelpDeskProjectRepository _helpDeskProjectRepository;
    private readonly IProjectAiWorkspaceAssignmentRepository _assignmentRepository;
    private readonly HelpDeskProjectAiWorkspaceAssignmentDtoMapper _assignmentDtoMapper;

    public KBProjectAppService(
        IHelpDeskProjectRepository helpDeskProjectRepository,
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        HelpDeskProjectAiWorkspaceAssignmentDtoMapper assignmentDtoMapper)
    {
        _helpDeskProjectRepository = helpDeskProjectRepository;
        _assignmentRepository = assignmentRepository;
        _assignmentDtoMapper = assignmentDtoMapper;
    }

    [Authorize(KnowledgeBasePermissions.Projects.Default)]
    public virtual async Task<KBProjectDto> GetAsync(Guid id)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, id);
        var project = await _helpDeskProjectRepository.GetAsync(id);
        return await MapToDtoAsync(project);
    }

    [AllowAnonymous]
    public virtual async Task<KBPublicProjectDto> GetPublicAsync(Guid id)
    {
        var project = await _helpDeskProjectRepository.FindAsync(id);
        if (!IsVisiblePublicProject(project))
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject));
        }

        return MapToPublicDto(project!);
    }

    [AllowAnonymous]
    public virtual async Task<KBPublicProjectDto> GetDefaultPublicAsync()
    {
        var project = (await _helpDeskProjectRepository.GetActiveListAsync())
            .Where(x => x.GetIsKnowledgeBasePublic())
            .OrderBy(x => x.Name)
            .FirstOrDefault();

        if (project == null)
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject));
        }

        return MapToPublicDto(project);
    }

    [AllowAnonymous]
    public virtual async Task<KBPublicProjectDto> GetPublicBySlugAsync(string slug)
    {
        var normalized = SufiChain.SufiPlatform.HelpDesk.Projects.HelpDeskProjectSlugNormalizer.Normalize(slug);
        var project = await _helpDeskProjectRepository.FindBySlugAsync(normalized);

        if (!IsVisiblePublicProject(project))
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject));
        }

        return MapToPublicDto(project!);
    }

    [Authorize(KnowledgeBasePermissions.Projects.Default)]
    public virtual async Task<PagedResultDto<KBProjectListDto>> GetListAsync(GetKBProjectsInput input)
    {
        var query = (await _helpDeskProjectRepository.GetListAsync()).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            query = query.Where(x =>
                x.Name.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                x.Slug.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                (x.Description?.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (input.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == input.IsActive.Value);
        }

        if (input.StorageType.HasValue)
        {
            query = query.Where(x => x.StorageType == input.StorageType.Value);
        }

        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        query = query.Where(project => scope.Allows(project.Id));
        query = ApplySorting(query, input.Sorting);

        var totalCount = query.LongCount();
        var items = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(MapToListDto)
            .ToList();

        return new PagedResultDto<KBProjectListDto>(totalCount, items);
    }

    protected virtual KBPublicProjectDto MapToPublicDto(HelpDeskProject project)
    {
        return new KBPublicProjectDto
        {
            Id = project.Id,
            Slug = project.Slug,
            Name = project.Name,
            Description = project.Description,
            DefaultLanguage = project.GetDefaultLanguage(),
            IsActive = project.IsActive,
            IsKnowledgeBasePublic = project.GetIsKnowledgeBasePublic(),
            Languages = project.GetLanguages()
        };
    }

    protected virtual async Task<KBProjectDto> MapToDtoAsync(HelpDeskProject project)
    {
        var assignments = await _assignmentRepository.GetListByProjectAsync(project.Id);
        return await MapToDtoAsync(project, assignments);
    }

    protected virtual async Task<KBProjectDto> MapToDtoAsync(
        HelpDeskProject project,
        List<ProjectAiWorkspaceAssignment> assignments)
    {
        var assignmentDtos = await _assignmentDtoMapper.MapListAsync(assignments.OrderBy(x => x.Purpose));

        return new KBProjectDto
        {
            Id = project.Id,
            TenantId = project.TenantId,
            Slug = project.Slug,
            Key = project.Key,
            Name = project.Name,
            Description = project.Description,
            DefaultLanguage = project.GetDefaultLanguage(),
            IsActive = project.IsActive,
            IsKnowledgeBasePublic = project.GetIsKnowledgeBasePublic(),
            StorageType = project.StorageType,
            CreationTime = project.CreationTime,
            CreatorId = project.CreatorId,
            LastModificationTime = project.LastModificationTime,
            LastModifierId = project.LastModifierId,
            IsDeleted = project.IsDeleted,
            DeleterId = project.DeleterId,
            DeletionTime = project.DeletionTime,
            Languages = project.GetLanguages(),
            AiWorkspaceAssignments = assignmentDtos
        };
    }

    protected virtual KBProjectListDto MapToListDto(HelpDeskProject project)
    {
        return new KBProjectListDto
        {
            Id = project.Id,
            Slug = project.Slug,
            Name = project.Name,
            Description = project.Description,
            DefaultLanguage = project.GetDefaultLanguage(),
            IsActive = project.IsActive,
            IsKnowledgeBasePublic = project.GetIsKnowledgeBasePublic(),
            StorageType = project.StorageType,
            Languages = project.GetLanguages(),
            CreationTime = project.CreationTime,
            CreatorId = project.CreatorId,
            LastModificationTime = project.LastModificationTime,
            LastModifierId = project.LastModifierId,
            IsDeleted = project.IsDeleted,
            DeleterId = project.DeleterId,
            DeletionTime = project.DeletionTime
        };
    }

    protected virtual IEnumerable<HelpDeskProject> ApplySorting(
        IEnumerable<HelpDeskProject> query,
        string? sorting)
    {
        return sorting?.Trim().ToLowerInvariant() switch
        {
            "name desc" => query.OrderByDescending(x => x.Name),
            "slug" => query.OrderBy(x => x.Slug),
            "slug desc" => query.OrderByDescending(x => x.Slug),
            "creationtime" => query.OrderBy(x => x.CreationTime),
            "creationtime desc" => query.OrderByDescending(x => x.CreationTime),
            _ => query.OrderBy(x => x.Name)
        };
    }

    private static bool IsVisiblePublicProject(HelpDeskProject? project)
    {
        return project != null && project.IsPublicKnowledgeBase();
    }

}
