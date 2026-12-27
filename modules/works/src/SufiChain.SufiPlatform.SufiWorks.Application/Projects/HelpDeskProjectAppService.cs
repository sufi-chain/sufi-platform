using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;
using Volo.Abp.EventBus.Local;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectAppService : SufiApplicationService, IHelpDeskProjectAppService
{
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly IProjectAiWorkspaceAssignmentRepository _assignmentRepository;
    private readonly IHelpDeskProjectAiWorkspaceAssignmentInitializer _assignmentInitializer;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly IEnumerable<IHelpDeskProjectLanguageRemovalValidator> _languageRemovalValidators;
    private readonly AbpLocalizationOptions _localizationOptions;
    private readonly IKBStoragePolicyChecker _storagePolicyChecker;
    private readonly IHelpDeskProjectAccessGrantRepository _accessGrantRepository;

    public HelpDeskProjectAppService(
        IHelpDeskProjectRepository projectRepository,
        IProjectAiWorkspaceAssignmentRepository assignmentRepository,
        IHelpDeskProjectAiWorkspaceAssignmentInitializer assignmentInitializer,
        IDistributedEventBus distributedEventBus,
        IEnumerable<IHelpDeskProjectLanguageRemovalValidator> languageRemovalValidators,
        IOptions<AbpLocalizationOptions> localizationOptions,
        IKBStoragePolicyChecker storagePolicyChecker,
        IHelpDeskProjectAccessGrantRepository accessGrantRepository)
    {
        _projectRepository = projectRepository;
        _assignmentRepository = assignmentRepository;
        _assignmentInitializer = assignmentInitializer;
        _distributedEventBus = distributedEventBus;
        _languageRemovalValidators = languageRemovalValidators;
        _localizationOptions = localizationOptions.Value;
        _storagePolicyChecker = storagePolicyChecker;
        _accessGrantRepository = accessGrantRepository;
    }

    [Authorize(HelpDeskPermissions.Projects.Default)]
    public virtual async Task<HelpDeskProjectDto> GetAsync(Guid id)
    {
        return MapToDto(await GetAccessibleProjectAsync(id));
    }

    [Authorize(HelpDeskPermissions.Projects.Default)]
    public virtual async Task<PagedResultDto<HelpDeskProjectListDto>> GetListAsync(GetHelpDeskProjectsInput input)
    {
        var projects = await _projectRepository.GetListAsync();
        var query = projects.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            query = query.Where(x =>
                x.Name.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                x.Slug.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                (x.Key?.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (x.Description?.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        if (input.IsActive.HasValue)
        {
            query = query.Where(x => x.IsActive == input.IsActive.Value);
        }
        if (input.IsKnowledgeBasePublic.HasValue)
        {
            query = query.Where(x => x.IsKnowledgeBasePublic == input.IsKnowledgeBasePublic.Value);
        }
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        query = query.Where(x => scope.Allows(x.Id));
        query = ApplySorting(query, input.Sorting);
        return new PagedResultDto<HelpDeskProjectListDto>(query.LongCount(), query.Skip(input.SkipCount).Take(input.MaxResultCount).Select(MapToListDto).ToList());
    }

    [Authorize(HelpDeskPermissions.Projects.Create)]
    public virtual async Task<HelpDeskProjectDto> CreateAsync(CreateHelpDeskProjectDto input)
    {
        await AssertNotOverProjectLimitAsync();
        var key = await ResolveKeyAsync(input.Key);
        var project = new HelpDeskProject(GuidGenerator.Create(), input.Name, await ResolveUniqueSlugAsync(input.Slug, input.Name), CurrentTenant.Id);
        project.SetKey(key);
        project.SetDescription(input.Description);
        await EnsureStorageTypeAllowedAsync(input.StorageType);
        project.SetStorageType(input.StorageType);
        InitializeProjectLanguagesIfEmpty(project);
        await _projectRepository.InsertAsync(project, autoSave: true);
        await _assignmentInitializer.EnsureDefaultAssignmentsAsync(project.Id, project.TenantId);
        await EnsureProjectFoldersAsync(project.Key!);
        var baseline = LazyServiceProvider.LazyGetService<IHelpDeskProjectCreatedBaseline>();
        if (baseline != null)
        {
            await baseline.EnsureAsync(project.Id, project.Name, project.TenantId);
        }

        await _distributedEventBus.PublishAsync(ToCreatedEto(project));
        return MapToDto(project);
    }

    protected virtual async Task AssertNotOverProjectLimitAsync()
    {
        var limit = await GetFeatureIntAsync(HelpDeskFeatures.Usage.MaxProjects);
        if (limit <= 0)
        {
            return;
        }

        var query = await _projectRepository.GetQueryableAsync();
        var current = await AsyncExecuter.CountAsync(query);
        if (current >= limit)
        {
            throw new BusinessException(HelpDeskErrorCodes.MaxProjectsReached)
                .WithData("Limit", limit);
        }
    }

    protected virtual async Task<int> GetFeatureIntAsync(string name)
    {
        var raw = await FeatureChecker.GetOrNullAsync(name);
        return int.TryParse(raw, out var value) ? value : 0;
    }

    [Authorize(HelpDeskPermissions.Projects.Edit)]
    public virtual async Task<HelpDeskProjectDto> UpdateAsync(Guid id, UpdateHelpDeskProjectDto input)
    {
        var project = await GetAccessibleProjectAsync(id);
        var wasActive = project.IsActive;
        var knowledgeBasePublic = project.GetIsKnowledgeBasePublic();
        project.SetName(input.Name);
        if (!string.IsNullOrWhiteSpace(input.Slug) && !string.Equals(project.Slug, input.Slug, StringComparison.OrdinalIgnoreCase))
        {
            project.SetSlug(await ResolveUniqueSlugAsync(input.Slug, input.Name, id));
        }

        var assignKey = string.IsNullOrEmpty(project.Key) && !string.IsNullOrWhiteSpace(input.Key);
        if (assignKey)
        {
            project.SetKey(await ResolveKeyAsync(input.Key, id));
        }
        else if (!string.IsNullOrEmpty(project.Key) && !string.IsNullOrWhiteSpace(input.Key))
        {
            project.SetKey(input.Key!);
        }
        if (input.IsActive) project.Activate(); else project.Deactivate();
        project.SetDescription(input.Description);
        if (input.StorageType != project.StorageType)
        {
            await EnsureStorageTypeAllowedAsync(input.StorageType);
        }

        project.SetStorageType(input.StorageType);
        await _projectRepository.UpdateAsync(project, autoSave: true);
        if (assignKey)
        {
            await EnsureProjectFoldersAsync(project.Key!);
        }
        await _distributedEventBus.PublishAsync(ToUpdatedEto(project));
        if (HelpDeskKnowledgeBaseIndexRefresh.Required(wasActive, project.IsActive, knowledgeBasePublic, publicFlagChanged: false))
        {
            await PublishKnowledgeBaseIndexRefreshAsync(project);
        }

        return MapToDto(project);
    }

    [Authorize(HelpDeskPermissions.Projects.Edit)]
    public virtual async Task<HelpDeskProjectDto> SetActiveAsync(Guid id, bool isActive)
    {
        var project = await GetAccessibleProjectAsync(id);
        var wasActive = project.IsActive;
        var knowledgeBasePublic = project.GetIsKnowledgeBasePublic();
        if (isActive)
        {
            project.Activate();
        }
        else
        {
            project.Deactivate();
        }

        await _projectRepository.UpdateAsync(project, autoSave: true);
        await _distributedEventBus.PublishAsync(ToUpdatedEto(project));
        if (HelpDeskKnowledgeBaseIndexRefresh.Required(wasActive, project.IsActive, knowledgeBasePublic, publicFlagChanged: false))
        {
            await PublishKnowledgeBaseIndexRefreshAsync(project);
        }

        return MapToDto(project);
    }

    [Authorize(HelpDeskPermissions.Projects.Edit)]
    public virtual async Task<HelpDeskProjectDto> SetKnowledgeBasePublicAsync(Guid id, SetHelpDeskKnowledgeBasePublicInput input)
    {
        var project = await GetAccessibleProjectAsync(id);
        var wasPublic = project.GetIsKnowledgeBasePublic();
        project.SetIsKnowledgeBasePublic(input.IsKnowledgeBasePublic);
        await _projectRepository.UpdateAsync(project, autoSave: true);
        if (HelpDeskKnowledgeBaseIndexRefresh.Required(
                project.IsActive,
                project.IsActive,
                wasPublic,
                publicFlagChanged: wasPublic != project.GetIsKnowledgeBasePublic()))
        {
            await PublishKnowledgeBaseIndexRefreshAsync(project);
        }

        return MapToDto(project);
    }

    protected virtual async Task PublishKnowledgeBaseIndexRefreshAsync(HelpDeskProject project)
    {
        var localEventBus = LazyServiceProvider.LazyGetService<ILocalEventBus>();
        if (localEventBus == null)
        {
            return;
        }

        await localEventBus.PublishAsync(new HelpDeskKnowledgeBaseVisibilityChangedEto
        {
            ProjectId = project.Id,
            TenantId = project.TenantId
        });
    }

    [Authorize(HelpDeskPermissions.Projects.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var project = await GetAccessibleProjectAsync(id);
        foreach (var grant in await _accessGrantRepository.GetListByProjectAsync(id))
        {
            await _accessGrantRepository.DeleteAsync(grant);
        }
        foreach (var assignment in await _assignmentRepository.GetListByProjectAsync(id))
        {
            await _assignmentRepository.DeleteAsync(assignment);
        }
        await _projectRepository.DeleteAsync(project, autoSave: true);
        await _distributedEventBus.PublishAsync(new HelpDeskProjectDeletedEto
        {
            Id = GuidGenerator.Create(),
            ProjectId = project.Id,
            TenantId = project.TenantId,
            OccurredAt = Clock.Now
        });
    }

    [Authorize(HelpDeskPermissions.Projects.ManageLanguages)]
    public virtual async Task<HelpDeskProjectDto> AddLanguageAsync(Guid id, HelpDeskProjectLanguageDto input)
    {
        var project = await GetAccessibleProjectAsync(id);

        var languageCode = NormalizeLanguageCode(input.LanguageCode);
        var displayName = Check.NotNullOrWhiteSpace(input.DisplayName, nameof(input.DisplayName), HelpDeskConsts.MaxLanguageDisplayNameLength).Trim();

        if (project.GetLanguages().Any(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(HelpDeskErrorCodes.DuplicateProjectLanguage).WithData("LanguageCode", languageCode);
        }

        project.AddLanguage(new HelpDeskProjectLanguageDto
        {
            LanguageCode = languageCode,
            DisplayName = displayName,
            Direction = input.Direction
        });

        await _projectRepository.UpdateAsync(project, autoSave: true);
        await _distributedEventBus.PublishAsync(ToUpdatedEto(project));
        return MapToDto(project);
    }

    [Authorize(HelpDeskPermissions.Projects.ManageLanguages)]
    public virtual async Task<HelpDeskProjectDto> RemoveLanguageAsync(Guid id, string languageCode)
    {
        var project = await GetAccessibleProjectAsync(id);

        languageCode = NormalizeLanguageCode(languageCode);
        if (string.Equals(project.GetDefaultLanguage(), languageCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(HelpDeskErrorCodes.DefaultLanguageRequired).WithData("LanguageCode", languageCode);
        }

        foreach (var validator in _languageRemovalValidators)
        {
            await validator.ValidateAsync(id, languageCode);
        }

        if (!project.GetLanguages().Any(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectLanguageNotFound).WithData("LanguageCode", languageCode);
        }

        project.RemoveLanguage(languageCode);
        await _projectRepository.UpdateAsync(project, autoSave: true);
        await _distributedEventBus.PublishAsync(ToUpdatedEto(project));
        return MapToDto(project);
    }

    [Authorize(HelpDeskPermissions.Projects.ManageLanguages)]
    public virtual async Task<HelpDeskProjectDto> SetDefaultLanguageAsync(Guid id, string languageCode)
    {
        var project = await GetAccessibleProjectAsync(id);

        languageCode = NormalizeLanguageCode(languageCode);
        if (!project.GetLanguages().Any(x => string.Equals(x.LanguageCode, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectLanguageNotFound).WithData("LanguageCode", languageCode);
        }

        project.SetDefaultLanguage(languageCode);
        await _projectRepository.UpdateAsync(project, autoSave: true);
        await _distributedEventBus.PublishAsync(ToUpdatedEto(project));
        return MapToDto(project);
    }

    protected virtual async Task EnsureStorageTypeAllowedAsync(StorageType storageType)
    {
        await _storagePolicyChecker.EnsureAllowedAsync(storageType);
    }

    protected virtual IEnumerable<HelpDeskProject> ApplySorting(IEnumerable<HelpDeskProject> query, string? sorting)
    {
        return sorting?.Trim().ToLowerInvariant() switch
        {
            "slug" => query.OrderBy(x => x.Slug),
            "slug desc" => query.OrderByDescending(x => x.Slug),
            "name desc" => query.OrderByDescending(x => x.Name),
            "isactive" => query.OrderBy(x => x.IsActive),
            "isactive desc" => query.OrderByDescending(x => x.IsActive),
            _ => query.OrderBy(x => x.Name)
        };
    }

    protected virtual async Task<string> ResolveUniqueSlugAsync(string? requestedSlug, string name, Guid? excludeProjectId = null)
    {
        var explicitSlug = !string.IsNullOrWhiteSpace(requestedSlug);
        var baseSlug = HelpDeskProjectSlugNormalizer.Normalize(explicitSlug ? requestedSlug! : name);
        if (explicitSlug)
        {
            var taken = await _projectRepository.FindBySlugAsync(baseSlug);
            if (taken != null && taken.Id != excludeProjectId)
            {
                throw new BusinessException(HelpDeskErrorCodes.ProjectSlugAlreadyExists)
                    .WithData("Slug", baseSlug);
            }

            return baseSlug;
        }

        var slug = baseSlug;
        var suffix = 2;
        while (true)
        {
            var existing = await _projectRepository.FindBySlugAsync(slug);
            if (existing == null || existing.Id == excludeProjectId)
            {
                return slug;
            }

            slug = $"{baseSlug}-{suffix++}";
        }
    }

    protected virtual HelpDeskProjectDto MapToDto(HelpDeskProject project)
    {
        return new HelpDeskProjectDto { Id = project.Id, TenantId = project.TenantId, Name = project.Name, Key = project.Key, Slug = project.Slug, Description = project.Description, DefaultLanguage = ResolveProjectDefaultLanguage(project), IsActive = project.IsActive, IsKnowledgeBasePublic = project.GetIsKnowledgeBasePublic(), StorageType = project.StorageType, Languages = ResolveProjectLanguages(project), CreationTime = project.CreationTime, CreatorId = project.CreatorId, LastModificationTime = project.LastModificationTime, LastModifierId = project.LastModifierId, IsDeleted = project.IsDeleted, DeleterId = project.DeleterId, DeletionTime = project.DeletionTime };
    }

    protected virtual HelpDeskProjectListDto MapToListDto(HelpDeskProject project)
    {
        return new HelpDeskProjectListDto { Id = project.Id, TenantId = project.TenantId, Name = project.Name, Key = project.Key, Slug = project.Slug, Description = project.Description, DefaultLanguage = ResolveProjectDefaultLanguage(project), IsActive = project.IsActive, IsKnowledgeBasePublic = project.GetIsKnowledgeBasePublic(), StorageType = project.StorageType, Languages = ResolveProjectLanguages(project), CreationTime = project.CreationTime, CreatorId = project.CreatorId, LastModificationTime = project.LastModificationTime, LastModifierId = project.LastModifierId, IsDeleted = project.IsDeleted, DeleterId = project.DeleterId, DeletionTime = project.DeletionTime };
    }

    protected virtual async Task<string> ResolveKeyAsync(string? requestedKey, Guid? excludeProjectId = null)
    {
        var key = HelpDeskProjectKeyNormalizer.Normalize(requestedKey);
        var prefix = HelpDeskConsts.DefaultTicketNumberPrefix;
        var settings = LazyServiceProvider.LazyGetService<ISettingProvider>();
        if (settings != null)
        {
            prefix = await settings.GetOrNullAsync(HelpDeskSettings.TicketNumberPrefix) ?? prefix;
        }

        if (string.Equals(key + "-", prefix.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectKeyReserved)
                .WithData("Key", key);
        }

        var taken = await _projectRepository.FindByKeyAsync(key);
        if (taken != null && taken.Id != excludeProjectId)
        {
            throw new BusinessException(HelpDeskErrorCodes.ProjectKeyAlreadyExists)
                .WithData("Key", key);
        }

        return key;
    }

    protected virtual async Task EnsureProjectFoldersAsync(string key)
    {
        var folders = LazyServiceProvider.LazyGetService<IHelpDeskProjectFolderProvisioner>();
        if (folders != null)
        {
            await folders.EnsureAsync(key);
        }
    }

    protected virtual HelpDeskProjectCreatedEto ToCreatedEto(HelpDeskProject project)
    {
        return new HelpDeskProjectCreatedEto
        {
            Id = GuidGenerator.Create(),
            ProjectId = project.Id,
            TenantId = project.TenantId,
            OccurredAt = Clock.Now,
            Name = project.Name,
            Slug = project.Slug
        };
    }

    protected virtual HelpDeskProjectUpdatedEto ToUpdatedEto(HelpDeskProject project)
    {
        return new HelpDeskProjectUpdatedEto
        {
            Id = GuidGenerator.Create(),
            ProjectId = project.Id,
            TenantId = project.TenantId,
            OccurredAt = Clock.Now,
            Name = project.Name,
            Slug = project.Slug,
            IsActive = project.IsActive
        };
    }

    protected virtual string NormalizeLanguageCode(string languageCode)
    {
        languageCode = Check.NotNullOrWhiteSpace(languageCode, nameof(languageCode), HelpDeskConsts.MaxLanguageCodeLength).Trim().ToLowerInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(languageCode, "^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})?$"))
        {
            throw new BusinessException(HelpDeskErrorCodes.InvalidLanguageCode).WithData("LanguageCode", languageCode);
        }

        return languageCode;
    }

    protected virtual string GetHostDefaultLanguage()
    {
        return _localizationOptions.Languages.FirstOrDefault()?.CultureName
               ?? _localizationOptions.Languages.FirstOrDefault()?.UiCultureName
               ?? "en";
    }

    protected virtual void InitializeProjectLanguagesIfEmpty(HelpDeskProject project)
    {
        if (project.GetLanguages().Count > 0)
        {
            return;
        }

        var defaultLanguage = GetHostConfiguredLanguages().FirstOrDefault()
                              ?? new HelpDeskProjectLanguageDto
                              {
                                  LanguageCode = GetHostDefaultLanguage(),
                                  DisplayName = GetHostDefaultLanguage(),
                                  Direction = LanguageDirection.LTR
                              };

        project.SetDefaultLanguage(defaultLanguage.LanguageCode);
        project.SetLanguages([defaultLanguage]);
    }

    protected virtual List<HelpDeskProjectLanguageDto> ResolveProjectLanguages(HelpDeskProject project)
    {
        var languages = project.GetLanguages();
        if (languages.Count > 0)
        {
            return languages;
        }

        return GetHostConfiguredLanguages().Take(1).ToList();
    }

    protected virtual string ResolveProjectDefaultLanguage(HelpDeskProject project)
    {
        if (project.GetLanguages().Count > 0)
        {
            return project.GetDefaultLanguage();
        }

        return GetHostDefaultLanguage();
    }

    protected virtual async Task<HelpDeskProject> GetAccessibleProjectAsync(Guid id)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, id);
        return await _projectRepository.GetAsync(id);
    }

    protected virtual List<HelpDeskProjectLanguageDto> GetHostConfiguredLanguages()
    {
        return _localizationOptions.Languages
            .Select(x => new HelpDeskProjectLanguageDto
            {
                LanguageCode = string.IsNullOrWhiteSpace(x.CultureName) ? x.UiCultureName : x.CultureName,
                DisplayName = x.DisplayName,
                Direction = IsRtlLanguage(x.CultureName ?? x.UiCultureName) ? LanguageDirection.RTL : LanguageDirection.LTR
            })
            .DistinctBy(x => x.LanguageCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    protected virtual bool IsRtlLanguage(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        return languageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase)
               || languageCode.StartsWith("ar", StringComparison.OrdinalIgnoreCase)
               || languageCode.StartsWith("he", StringComparison.OrdinalIgnoreCase)
               || languageCode.StartsWith("ur", StringComparison.OrdinalIgnoreCase);
    }
}
