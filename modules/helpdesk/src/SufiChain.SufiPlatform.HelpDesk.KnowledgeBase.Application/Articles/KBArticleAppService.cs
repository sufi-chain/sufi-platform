using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Files;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Storage;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

[RequiresFeature(HelpDeskFeatures.Names.KnowledgeBase)]
public class KBArticleAppService : SufiApplicationService, IKBArticleAppService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly IKBArticleVersionRepository _versionRepository;
    private readonly IHelpDeskProjectRepository _projectRepository;
    private readonly KBArticleManager _articleManager;
    private readonly KBStorageManager _storageManager;

    public KBArticleAppService(
        IKBArticleRepository articleRepository,
        IKBArticleVersionRepository versionRepository,
        IHelpDeskProjectRepository projectRepository,
        KBArticleManager articleManager,
        KBStorageManager storageManager)
    {
        _articleRepository = articleRepository;
        _versionRepository = versionRepository;
        _projectRepository = projectRepository;
        _articleManager = articleManager;
        _storageManager = storageManager;
    }

    [Authorize(KnowledgeBasePermissions.Articles.Default)]
    public virtual async Task<KBArticleDetailDto> GetAsync(Guid id, string? languageCode = null)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            var project = await _projectRepository.FindAsync(article.ProjectId);
            languageCode = project?.GetDefaultLanguage();
        }

        var detail = MapToDetailDto(article, article.GetPreferredTranslation(languageCode));
        if (!await CanViewHistoryAsync())
        {
            detail.Versions = [];
        }

        return detail;
    }

    [Authorize(KnowledgeBasePermissions.Articles.Default)]
    public virtual async Task<PagedResultDto<KBArticleListDto>> GetListAsync(GetKBArticlesInput input)
    {
        var articles = await _articleRepository.GetListAsync(includeDetails: true);
        var query = ApplyArticleListFilters(articles, input);
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (input.ProjectId.HasValue)
        {
            scope.Ensure(input.ProjectId);
        }

        query = query.WhereAllowed(scope, article => article.ProjectId);

        var preferredLanguageByProject = await GetPreferredLanguageByProjectAsync(input);

        query = query.Where(x =>
            x.FindPreferredTranslation(ResolvePreferredLanguageCode(x.ProjectId, input.LanguageCode, preferredLanguageByProject)) != null);

        query = ApplySorting(query, input.Sorting, input.LanguageCode, preferredLanguageByProject);

        var totalCount = query.LongCount();
        var items = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(x => MapToListDto(
                x,
                x.FindPreferredTranslation(ResolvePreferredLanguageCode(x.ProjectId, input.LanguageCode, preferredLanguageByProject))!))
            .ToList();

        return new PagedResultDto<KBArticleListDto>(totalCount, items);
    }

    [AllowAnonymous]
    public virtual async Task<PagedResultDto<KBPublicArticleListDto>> GetPublicListAsync(GetKBArticlesInput input)
    {
        var projects = (await _projectRepository.GetListAsync()).ToDictionary(project => project.Id);
        if (input.ProjectId.HasValue
            && (!projects.TryGetValue(input.ProjectId.Value, out var requestedProject)
                || !requestedProject.IsPublicKnowledgeBase()))
        {
            return new PagedResultDto<KBPublicArticleListDto>(0, []);
        }

        var publicInput = new GetKBArticlesInput
        {
            ProjectId = input.ProjectId,
            CategoryId = input.CategoryId,
            Keyword = input.Keyword,
            LanguageCode = input.LanguageCode,
            Status = ArticleStatus.Published,
            Visibility = ArticleVisibility.Public,
            Sorting = input.Sorting,
            SkipCount = input.SkipCount,
            MaxResultCount = input.MaxResultCount
        };

        var articles = await _articleRepository.GetListAsync(includeDetails: true);
        var query = ApplyArticleListFilters(articles, publicInput)
            .Where(article => projects.TryGetValue(article.ProjectId, out var project)
                && KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(
                    project,
                    article,
                    string.IsNullOrWhiteSpace(publicInput.LanguageCode) ? project.GetDefaultLanguage() : publicInput.LanguageCode));

        var preferredLanguageByProject = await GetPreferredLanguageByProjectAsync(publicInput);

        query = query.Where(x =>
            x.FindPreferredTranslation(ResolvePreferredLanguageCode(x.ProjectId, publicInput.LanguageCode, preferredLanguageByProject)) != null);

        query = ApplySorting(query, publicInput.Sorting, publicInput.LanguageCode, preferredLanguageByProject);

        var totalCount = query.LongCount();
        var items = query
            .Skip(publicInput.SkipCount)
            .Take(publicInput.MaxResultCount)
            .Select(x => MapToPublicListDto(
                x,
                x.FindPreferredTranslation(ResolvePreferredLanguageCode(x.ProjectId, publicInput.LanguageCode, preferredLanguageByProject))!))
            .ToList();

        return new PagedResultDto<KBPublicArticleListDto>(totalCount, items);
    }

    [AllowAnonymous]
    public virtual async Task<ListResultDto<KBPublicArticleListDto>> GetRelatedPublicAsync(
        Guid projectId,
        Guid articleId,
        Guid? categoryId,
        string languageCode)
    {
        if (categoryId is not Guid category || category == Guid.Empty)
        {
            return new ListResultDto<KBPublicArticleListDto>([]);
        }

        var project = await _projectRepository.FindAsync(projectId);
        if (project == null || !project.IsPublicKnowledgeBase())
        {
            return new ListResultDto<KBPublicArticleListDto>([]);
        }

        var language = string.IsNullOrWhiteSpace(languageCode) ? project.GetDefaultLanguage() : languageCode;
        var articles = await _articleRepository.GetListWithTranslationsAsync();
        var items = articles
            .Where(article => article.Id != articleId
                && article.ProjectId == projectId
                && article.CategoryId == category
                && KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, language))
            .Select(article => new
            {
                article,
                translation = article.FindPreferredTranslation(language)
            })
            .Where(item => item.translation != null)
            .OrderByDescending(item => item.article.CreationTime)
            .Take(8)
            .Select(item => MapToPublicListDto(item.article, item.translation!))
            .ToList();

        return new ListResultDto<KBPublicArticleListDto>(items);
    }

    [Authorize(HelpDeskPermissions.Projects.Default)]
    public virtual async Task<KnowledgeBasePublicVisibilitySummaryDto> GetPublicVisibilitySummaryAsync(Guid projectId)
    {
        var project = await _projectRepository.FindAsync(projectId);
        if (project == null)
        {
            throw new EntityNotFoundException(typeof(HelpDeskProject));
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);

        var articles = (await _articleRepository.GetListAsync(includeDetails: true))
            .Where(article => article.ProjectId == projectId)
            .ToList();
        var languages = KnowledgeBasePublicVisibility.OfferedLanguages(project)
            .Select(language => new KnowledgeBasePublicLanguageCountDto
            {
                LanguageCode = language.LanguageCode,
                DisplayName = string.IsNullOrWhiteSpace(language.DisplayName) ? language.LanguageCode : language.DisplayName,
                PublicPublishedCount = articles.Count(article =>
                    KnowledgeBasePublicVisibility.WouldBeArticlePubliclyVisible(project, article, language.LanguageCode))
            })
            .ToList();

        return new KnowledgeBasePublicVisibilitySummaryDto
        {
            TotalArticleCount = articles.Count,
            PublicPublishedCount = articles.Count(article =>
                KnowledgeBasePublicVisibility.WouldBeArticlePubliclyVisible(project, article, languageCode: null)),
            Languages = languages
        };
    }

    [Authorize(KnowledgeBasePermissions.Articles.Create)]
    public virtual async Task<KBArticleDto> CreateAsync(CreateKBArticleDto input)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        await EnsureProjectExistsForArticleAsync(input.ProjectId);

        var article = await _articleManager.CreateAsync(
            input.ProjectId,
            input.CategoryId,
            input.Title,
            input.Slug,
            input.Content,
            input.LanguageCode,
            CurrentTenant.Id);

        article.SetVisibility(input.Visibility);
        await _articleRepository.InsertAsync(article);
        var translation = article.GetTranslation(input.LanguageCode);
        await CreateVersionAsync(article, translation, L["KnowledgeBase:ArticleCreated"].Value);
        await _storageManager.SyncArticleContentAsync(article, translation, L["KnowledgeBase:ArticleCreated"].Value);

        return MapToDto(article, translation);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Edit)]
    public virtual async Task<KBArticleDto> UpdateAsync(Guid id, UpdateKBArticleDto input)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        EnsureSameTenant(article);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        await EnsureProjectExistsForArticleAsync(article.ProjectId);
        if (article.Status == ArticleStatus.Archived)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.CannotUpdateArchivedArticle)
                .WithData("ArticleId", article.Id);
        }

        // HDK-08: a blank body from a failed editor load or AI turn must never replace the saved body.
        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new BusinessException(
                    KnowledgeBaseErrorCodes.ArticleContentRequired,
                    L["KnowledgeBase:ContentRequired"].Value)
                .WithData("ArticleId", article.Id)
                .WithData("LanguageCode", input.LanguageCode);
        }

        if (await ShouldStagePublishedEditAsync(article))
        {
            await StagePublishedEditAsync(article, input);
            return MapToDto(article, article.GetTranslation(input.LanguageCode));
        }

        if (input.CategoryId.HasValue && input.CategoryId.Value != article.CategoryId)
        {
            await _articleManager.EnsureCategoryExistsAsync(article.ProjectId, input.CategoryId.Value, CurrentTenant.Id);
            article.MoveToCategory(input.CategoryId.Value);
        }

        article.SetVisibility(input.Visibility);
        var translation = article.FindTranslation(input.LanguageCode);
        if (translation == null)
        {
            translation = await _articleManager.AddTranslationAsync(
                article,
                input.LanguageCode,
                input.Title,
                input.Slug,
                input.Content);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(input.Slug) && !string.Equals(input.Slug, translation.Slug, StringComparison.OrdinalIgnoreCase))
            {
                await _articleManager.ChangeSlugAsync(article, input.LanguageCode, input.Slug);
            }

            article.UpdateTranslation(input.LanguageCode, input.Title, input.Content, Clock.Now);
            translation = article.GetTranslation(input.LanguageCode);
        }

        var commitMessage = string.IsNullOrWhiteSpace(input.CommitMessage)
            ? L["KnowledgeBase:ArticleUpdated"].Value
            : input.CommitMessage;

        translation = article.GetTranslation(input.LanguageCode);
        await CreateVersionAsync(article, translation, commitMessage);
        await _storageManager.SyncArticleContentAsync(article, translation, commitMessage);
        await _articleRepository.UpdateAsync(article);

        return MapToDto(article, translation);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        article.Archive(Clock.Now);
        foreach (var translation in article.Translations)
        {
            await _storageManager.DeleteArticleContentAsync(article, translation);
        }

        await _articleRepository.UpdateAsync(article);
        await _articleRepository.DeleteAsync(article);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Publish)]
    public virtual async Task<KBArticleDto> PublishAsync(Guid id, PublishKBArticleDto input)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        EnsureSameTenant(article);
        using (CurrentTenant.Change(article.TenantId))
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
            await EnsureHumanPublicationAsync();

            var appliedPending = await ApplyPendingPublicationsAsync(article);
            if (article.Status != ArticleStatus.Published)
            {
                _articleManager.Publish(article, Clock.Now);
            }
            else if (!appliedPending)
            {
                throw new ArticleAlreadyPublishedException(article.Id);
            }

            var commitMessage = string.IsNullOrWhiteSpace(input.CommitMessage)
                ? L["KnowledgeBase:ArticlePublished"].Value
                : input.CommitMessage;

            foreach (var translation in article.Translations)
            {
                await CreateVersionAsync(article, translation, commitMessage);
            }

            await _articleRepository.UpdateAsync(article);

            foreach (var translation in article.Translations)
            {
                var storageResult = await _storageManager.SyncArticleContentAsync(article, translation, commitMessage);
                article.Versions.LastOrDefault(version => version.LanguageCode == translation.LanguageCode)
                    ?.SetGitCommitHash(storageResult.CommitHash);
            }

            await _articleRepository.UpdateAsync(article);
            return MapToDto(article, article.GetPreferredTranslation());
        }
    }

    [Authorize(KnowledgeBasePermissions.Articles.Publish)]
    public virtual async Task<KBArticleDto> UnpublishAsync(Guid id)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        EnsureSameTenant(article);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        await EnsureHumanPublicationAsync();
        _articleManager.Unpublish(article, Clock.Now);
        await _articleRepository.UpdateAsync(article);
        return MapToDto(article, article.GetPreferredTranslation());
    }

    [Authorize(KnowledgeBasePermissions.Articles.Delete)]
    public virtual async Task<KBArticleDto> ArchiveAsync(Guid id)
    {
        var article = await _articleRepository.GetAsync(id, includeDetails: true);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
        article.Archive(Clock.Now);
        await _articleRepository.UpdateAsync(article);
        return MapToDto(article, article.GetPreferredTranslation());
    }

    [AllowAnonymous]
    public virtual async Task<KBPublicArticleDto> GetBySlugAsync(Guid projectId, string languageCode, string slug)
    {
        var project = await _projectRepository.FindAsync(projectId);
        if (project == null)
        {
            throw new EntityNotFoundException(typeof(KBArticle));
        }

        var article = await _articleRepository.FindBySlugAsync(projectId, languageCode, slug, includeDetails: true);
        var translation = article?.FindTranslation(languageCode);
        if (!IsPublicTranslation(project, article, translation, languageCode))
        {
            var fallback = project.GetDefaultLanguage();
            if (!string.IsNullOrWhiteSpace(fallback)
                && !string.Equals(fallback, languageCode, StringComparison.OrdinalIgnoreCase))
            {
                article = await _articleRepository.FindBySlugAsync(projectId, fallback, slug, includeDetails: true);
                translation = article?.FindTranslation(fallback);
                languageCode = fallback;
            }
        }

        if (!IsPublicTranslation(project, article, translation, languageCode))
        {
            throw new EntityNotFoundException(typeof(KBArticle));
        }

        return MapToPublicDto(project, article!, translation!);
    }

    [AllowAnonymous]
    public virtual async Task<KBPublicArticleDto> GetPublishedVersionAsync(
        Guid projectId,
        string languageCode,
        string slug,
        int versionNumber)
    {
        if (versionNumber < 1)
        {
            throw new EntityNotFoundException(typeof(KBArticleVersion));
        }

        var project = await _projectRepository.FindAsync(projectId);
        if (project == null)
        {
            throw new EntityNotFoundException(typeof(KBArticle));
        }

        var article = await _articleRepository.FindBySlugAsync(projectId, languageCode, slug, includeDetails: true);
        var translation = article?.FindTranslation(languageCode);
        if (!IsPublicTranslation(project, article, translation, languageCode))
        {
            throw new EntityNotFoundException(typeof(KBArticle));
        }

        var version = await _versionRepository.FindByVersionNumberAsync(article!.Id, versionNumber, languageCode);
        if (version == null || !version.IsPubliclyReadable() || !SameTenant(version.TenantId, article.TenantId))
        {
            throw new EntityNotFoundException(typeof(KBArticleVersion));
        }

        var dto = MapToPublicDto(project, article, translation!);
        dto.Title = version.Title;
        dto.Content = version.Content;
        dto.VersionNumber = version.VersionNumber;
        dto.PublishedTime = version.PublishedTime;
        dto.AuthorName = version.AuthorName;
        dto.LastModificationTime = version.PublishedTime ?? version.CreationTime;
        return dto;
    }

    private static bool SameTenant(Guid? versionTenantId, Guid? articleTenantId)
    {
        return versionTenantId == null || versionTenantId == articleTenantId;
    }

    private static bool IsPublicTranslation(
        HelpDeskProject project,
        KBArticle? article,
        KBArticleTranslation? translation,
        string? languageCode)
    {
        return translation != null
            && KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, languageCode);
    }

    [AllowAnonymous]
    public virtual async Task IncrementViewCountAsync(Guid id)
    {
        var article = await _articleRepository.FindAsync(id, includeDetails: true);
        var project = article == null
            ? null
            : await _projectRepository.FindAsync(article.ProjectId);

        if (!KnowledgeBasePublicVisibility.IsArticlePubliclyVisible(project, article, languageCode: null))
        {
            throw new EntityNotFoundException(typeof(KBArticle));
        }

        article!.IncrementViewCount();
        await _articleRepository.UpdateAsync(article);
    }

    protected virtual void EnsureSameTenant(KBArticle article)
    {
        if (article.TenantId != CurrentTenant.Id)
        {
            throw new EntityNotFoundException(typeof(KBArticle), article.Id);
        }
    }

    protected virtual async Task EnsureHumanPublicationAsync()
    {
        if (_articleManager.IsAutomatedPublisher)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.AutomatedPublishForbidden);
        }

        var checker = LazyServiceProvider?.LazyGetService<IPermissionChecker>();
        if (checker != null && !await checker.IsGrantedAsync(KnowledgeBasePermissions.Articles.Publish))
        {
            throw new AbpAuthorizationException(
                KnowledgeBasePermissions.Articles.Publish,
                KnowledgeBasePermissions.Articles.Publish);
        }
    }

    protected virtual Task<bool> ShouldStagePublishedEditAsync(KBArticle article)
    {
        return Task.FromResult(article.Status == ArticleStatus.Published);
    }

    protected virtual async Task StagePublishedEditAsync(KBArticle article, UpdateKBArticleDto input)
    {
        var translation = article.GetTranslation(input.LanguageCode);
        var slug = string.IsNullOrWhiteSpace(input.Slug) ? translation.Slug : input.Slug;
        var categoryId = input.CategoryId ?? article.CategoryId;
        translation.SetDraft(input.Title, input.Content, slug, input.Visibility, categoryId);
        await _articleRepository.UpdateAsync(article);
    }

    protected virtual async Task<bool> ApplyPendingPublicationsAsync(KBArticle article)
    {
        var applied = false;
        foreach (var translation in article.Translations.ToList())
        {
            if (translation.HasDraft())
            {
                await ApplyDraftAsync(article, translation);
                applied = true;
                continue;
            }

            var pending = KnowledgeBasePendingPublication.FindLatest(article, translation.LanguageCode);
            if (pending == null)
            {
                continue;
            }

            KnowledgeBasePendingPublication.TryParse(
                pending,
                translation.Slug,
                article.Visibility,
                article.CategoryId,
                out var slug,
                out var visibility,
                out var categoryId);

            if (categoryId != article.CategoryId)
            {
                await _articleManager.EnsureCategoryExistsAsync(article.ProjectId, categoryId, CurrentTenant.Id);
                article.MoveToCategory(categoryId);
            }

            article.SetVisibility(visibility);
            if (!string.Equals(slug, translation.Slug, StringComparison.OrdinalIgnoreCase))
            {
                await _articleManager.ChangeSlugAsync(article, translation.LanguageCode, slug);
            }

            // HDK-08: a blank staged body is not an edit; publishing keeps the saved body.
            article.UpdateTranslation(translation.LanguageCode, pending.Title,
                string.IsNullOrWhiteSpace(pending.Content) ? translation.Content : pending.Content, Clock.Now);
            applied = true;
        }

        return applied;
    }

    protected virtual async Task ApplyDraftAsync(KBArticle article, KBArticleTranslation translation)
    {
        var slug = string.IsNullOrWhiteSpace(translation.DraftSlug) ? translation.Slug : translation.DraftSlug;
        var visibility = translation.DraftVisibility ?? article.Visibility;
        var categoryId = translation.DraftCategoryId ?? article.CategoryId;
        var title = translation.DraftTitle ?? translation.Title;
        // HDK-08: a blank staged body is not an edit; publishing keeps the saved body.
        var content = string.IsNullOrWhiteSpace(translation.DraftContent) ? translation.Content : translation.DraftContent;

        if (categoryId != article.CategoryId)
        {
            await _articleManager.EnsureCategoryExistsAsync(article.ProjectId, categoryId, CurrentTenant.Id);
            article.MoveToCategory(categoryId);
        }

        article.SetVisibility(visibility);
        if (!string.Equals(slug, translation.Slug, StringComparison.OrdinalIgnoreCase))
        {
            await _articleManager.ChangeSlugAsync(article, translation.LanguageCode, slug);
        }

        article.UpdateTranslation(translation.LanguageCode, title, content, Clock.Now);
        translation.ClearDraft();
    }

    protected virtual void ApplyPendingOverlay(KBArticleDto dto, KBArticle article, KBArticleTranslation translation)
    {
        if (translation.HasDraft())
        {
            dto.HasPendingPublication = true;
            dto.Title = translation.DraftTitle ?? dto.Title;
            dto.Content = translation.DraftContent ?? dto.Content;
            if (!string.IsNullOrWhiteSpace(translation.DraftSlug))
            {
                dto.Slug = translation.DraftSlug;
            }

            if (translation.DraftVisibility.HasValue)
            {
                dto.Visibility = translation.DraftVisibility.Value;
            }

            if (translation.DraftCategoryId.HasValue)
            {
                dto.CategoryId = translation.DraftCategoryId.Value;
            }

            return;
        }

        var pending = KnowledgeBasePendingPublication.FindLatest(article, translation.LanguageCode);
        if (pending == null)
        {
            return;
        }

        dto.HasPendingPublication = true;
        dto.Title = pending.Title;
        // HDK-08: a blank staged body must not open as an empty editor that says "Saved".
        dto.Content = string.IsNullOrWhiteSpace(pending.Content) ? dto.Content : pending.Content;
        if (KnowledgeBasePendingPublication.TryParse(
                pending,
                translation.Slug,
                article.Visibility,
                article.CategoryId,
                out var slug,
                out var visibility,
                out var categoryId))
        {
            dto.Slug = slug;
            dto.Visibility = visibility;
            dto.CategoryId = categoryId;
        }
    }

    protected virtual async Task EnsureProjectExistsForArticleAsync(Guid projectId)
    {
        // Uses the HelpDesk project repository, which shares the SufiHelpDesk
        // logical database with the KB article write path after connection mapping.
        var project = await _projectRepository.FindAsync(projectId);
        if (project == null)
        {
            throw new BusinessException(KnowledgeBaseErrorCodes.ProjectNotFound)
                .WithData("ProjectId", projectId);
        }
    }

    protected virtual async Task CreateVersionAsync(KBArticle article, KBArticleTranslation translation, string commitMessage, string? gitCommitHash = null)
    {
        var version = KBArticleVersion.CreateFromArticle(
            GuidGenerator.Create(),
            article,
            translation,
            commitMessage,
            gitCommitHash,
            CurrentUser.Id,
            Clock.Now,
            isDraft: article.Status != ArticleStatus.Published,
            authorName: CurrentAuthorName());

        article.AddVersion(version);
        await _versionRepository.InsertAsync(version);
    }

    protected virtual KBArticleDto MapToDto(KBArticle article, KBArticleTranslation translation)
    {
        var dto = new KBArticleDto
        {
            Id = article.Id,
            TenantId = article.TenantId,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            TranslationId = translation.Id,
            Title = translation.Title,
            Slug = translation.Slug,
            Content = translation.Content,
            Status = article.Status,
            LanguageCode = translation.LanguageCode,
            Visibility = article.Visibility,
            ViewCount = article.ViewCount,
            IsIndexed = article.IsIndexed,
            LastIndexedTime = article.LastIndexedTime,
            IndexingError = null,
            CreationTime = article.CreationTime,
            CreatorId = article.CreatorId,
            LastModificationTime = article.LastModificationTime,
            LastModifierId = article.LastModifierId,
            IsDeleted = article.IsDeleted,
            DeleterId = article.DeleterId,
            DeletionTime = article.DeletionTime,
            AvailableLanguageCodes = article.Translations.Select(x => x.LanguageCode).OrderBy(x => x).ToList()
        };
        ApplyPendingOverlay(dto, article, translation);
        return dto;
    }

    protected virtual KBArticleListDto MapToListDto(KBArticle article, KBArticleTranslation translation)
    {
        return new KBArticleListDto
        {
            Id = article.Id,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            TranslationId = translation.Id,
            Title = translation.Title,
            Slug = translation.Slug,
            Status = article.Status,
            LanguageCode = translation.LanguageCode,
            Visibility = article.Visibility,
            ViewCount = article.ViewCount,
            IsIndexed = article.IsIndexed,
            LastIndexedTime = article.LastIndexedTime,
            IndexingError = null,
            CreationTime = article.CreationTime,
            CreatorId = article.CreatorId,
            LastModificationTime = article.LastModificationTime,
            LastModifierId = article.LastModifierId,
            IsDeleted = article.IsDeleted,
            DeleterId = article.DeleterId,
            DeletionTime = article.DeletionTime,
            AvailableLanguageCodes = article.Translations.Select(x => x.LanguageCode).OrderBy(x => x).ToList()
        };
    }

    protected virtual KBPublicArticleListDto MapToPublicListDto(KBArticle article, KBArticleTranslation translation)
    {
        return new KBPublicArticleListDto
        {
            Id = article.Id,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            Title = translation.Title,
            Slug = translation.Slug,
            LanguageCode = translation.LanguageCode,
            CreationTime = article.CreationTime
        };
    }

    protected virtual KBPublicArticleDto MapToPublicDto(
        HelpDeskProject project,
        KBArticle article,
        KBArticleTranslation translation)
    {
        var offered = KnowledgeBasePublicVisibility.OfferedLanguages(project)
            .Select(language => language.LanguageCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new KBPublicArticleDto
        {
            Id = article.Id,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            Title = translation.Title,
            Slug = translation.Slug,
            Content = translation.Content,
            LanguageCode = translation.LanguageCode,
            CreationTime = article.CreationTime,
            LastModificationTime = article.LastModificationTime,
            Languages = article.Translations
                .Where(item => offered.Contains(item.LanguageCode))
                .OrderBy(item => item.LanguageCode, StringComparer.OrdinalIgnoreCase)
                .Select(item => new KBPublicArticleLanguageDto
                {
                    LanguageCode = item.LanguageCode,
                    Title = item.Title,
                    Slug = item.Slug
                })
                .ToList()
        };
    }

    protected virtual KBArticleDetailDto MapToDetailDto(KBArticle article, KBArticleTranslation translation)
    {
        var dto = new KBArticleDetailDto
        {
            Id = article.Id,
            TenantId = article.TenantId,
            ProjectId = article.ProjectId,
            CategoryId = article.CategoryId,
            TranslationId = translation.Id,
            Title = translation.Title,
            Slug = translation.Slug,
            Content = translation.Content,
            Status = article.Status,
            LanguageCode = translation.LanguageCode,
            Visibility = article.Visibility,
            ViewCount = article.ViewCount,
            IsIndexed = article.IsIndexed,
            LastIndexedTime = article.LastIndexedTime,
            IndexingError = null,
            CreationTime = article.CreationTime,
            CreatorId = article.CreatorId,
            LastModificationTime = article.LastModificationTime,
            LastModifierId = article.LastModifierId,
            IsDeleted = article.IsDeleted,
            DeleterId = article.DeleterId,
            DeletionTime = article.DeletionTime,
            AvailableLanguageCodes = article.Translations.Select(x => x.LanguageCode).OrderBy(x => x).ToList(),
            Versions = article.Versions
                .Where(x => string.Equals(x.LanguageCode, translation.LanguageCode, StringComparison.OrdinalIgnoreCase))
                .Select(MapToVersionListDto)
                .OrderByDescending(x => x.VersionNumber)
                .ToList(),
            Attachments = article.Attachments.Select(MapToAttachmentDto).ToList(),
            Translations = article.Translations.Select(MapToTranslationDto).OrderBy(x => x.LanguageCode).ToList()
        };
        ApplyPendingOverlay(dto, article, translation);
        return dto;
    }

    protected virtual KBArticleTranslationDto MapToTranslationDto(KBArticleTranslation translation)
    {
        return new KBArticleTranslationDto
        {
            Id = translation.Id,
            ArticleId = translation.ArticleId,
            LanguageCode = translation.LanguageCode,
            Title = translation.Title,
            Slug = translation.Slug,
            Content = translation.Content,
            CreationTime = translation.CreationTime,
            CreatorId = translation.CreatorId,
            LastModificationTime = translation.LastModificationTime,
            LastModifierId = translation.LastModifierId,
            IsDeleted = translation.IsDeleted,
            DeleterId = translation.DeleterId,
            DeletionTime = translation.DeletionTime
        };
    }

    protected virtual KBArticleVersionListDto MapToVersionListDto(KBArticleVersion version)
    {
        return new KBArticleVersionListDto
        {
            Id = version.Id,
            ArticleId = version.ArticleId,
            LanguageCode = version.LanguageCode,
            VersionNumber = version.VersionNumber,
            Title = version.Title,
            CommitMessage = version.CommitMessage,
            GitCommitHash = version.GitCommitHash,
            CreatedBy = version.CreatedBy,
            AuthorName = version.AuthorName,
            CreationTime = version.CreationTime,
            PublishedTime = version.PublishedTime,
            IsDraft = version.IsDraft
        };
    }

    protected virtual async Task<bool> CanViewHistoryAsync()
    {
        var checker = LazyServiceProvider?.LazyGetService<IPermissionChecker>();
        if (checker == null)
        {
            return true;
        }

        return await checker.IsGrantedAsync(KnowledgeBasePermissions.Articles.ViewHistory);
    }

    protected virtual string? CurrentAuthorName()
    {
        var fullName = string.Join(
            ' ',
            new[] { CurrentUser.Name, CurrentUser.SurName }.Where(part => !string.IsNullOrWhiteSpace(part)));
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        return string.IsNullOrWhiteSpace(CurrentUser.UserName) ? null : CurrentUser.UserName;
    }

    protected virtual KBArticleAttachmentDto MapToAttachmentDto(KBArticleAttachment attachment)
    {
        return new KBArticleAttachmentDto
        {
            FileId = attachment.FileId,
            FileName = attachment.FileName,
            FileSize = attachment.FileSize,
            MimeType = attachment.MimeType,
            AttachedAt = attachment.AttachedAt
        };
    }

    protected virtual IEnumerable<KBArticle> ApplyArticleListFilters(IEnumerable<KBArticle> query, GetKBArticlesInput input)
    {
        if (input.ProjectId.HasValue)
        {
            query = query.Where(x => x.ProjectId == input.ProjectId.Value);
        }

        if (input.CategoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == input.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            query = query.Where(x =>
                x.Translations.Any(t =>
                    t.Title.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase) ||
                    t.Slug.Contains(input.Keyword, StringComparison.OrdinalIgnoreCase)));
        }

        if (input.Status.HasValue)
        {
            query = query.Where(x => x.Status == input.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.LanguageCode))
        {
            query = query.Where(x => x.Translations.Any(t => string.Equals(t.LanguageCode, input.LanguageCode, StringComparison.OrdinalIgnoreCase)));
        }

        if (input.Visibility.HasValue)
        {
            query = query.Where(x => x.Visibility == input.Visibility.Value);
        }

        return query;
    }

    protected virtual async Task<IReadOnlyDictionary<Guid, string>> GetPreferredLanguageByProjectAsync(GetKBArticlesInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.LanguageCode))
        {
            return new Dictionary<Guid, string>();
        }

        var projects = await _projectRepository.GetListAsync();
        if (input.ProjectId.HasValue)
        {
            projects = projects.Where(x => x.Id == input.ProjectId.Value).ToList();
        }

        return projects
            .Select(project => new
            {
                project.Id,
                DefaultLanguage = project.GetDefaultLanguage()
            })
            .Where(x => !string.IsNullOrWhiteSpace(x.DefaultLanguage))
            .ToDictionary(
                x => x.Id,
                x => x.DefaultLanguage,
                EqualityComparer<Guid>.Default);
    }

    protected virtual string? ResolvePreferredLanguageCode(
        Guid projectId,
        string? requestedLanguageCode,
        IReadOnlyDictionary<Guid, string> preferredLanguageByProject)
    {
        if (!string.IsNullOrWhiteSpace(requestedLanguageCode))
        {
            return requestedLanguageCode;
        }

        return preferredLanguageByProject.TryGetValue(projectId, out var defaultLanguage)
            ? defaultLanguage
            : null;
    }

    protected virtual IEnumerable<KBArticle> ApplySorting(
        IEnumerable<KBArticle> query,
        string? sorting,
        string? languageCode,
        IReadOnlyDictionary<Guid, string> preferredLanguageByProject)
    {
        string? Resolve(KBArticle article) =>
            ResolvePreferredLanguageCode(article.ProjectId, languageCode, preferredLanguageByProject);

        return sorting?.Trim().ToLowerInvariant() switch
        {
            "title" => query.OrderBy(x => x.GetPreferredTranslation(Resolve(x)).Title),
            "title desc" => query.OrderByDescending(x => x.GetPreferredTranslation(Resolve(x)).Title),
            "viewcount" => query.OrderBy(x => x.ViewCount),
            "viewcount desc" => query.OrderByDescending(x => x.ViewCount),
            "creationtime" => query.OrderBy(x => x.CreationTime),
            _ => query.OrderByDescending(x => x.CreationTime)
        };
    }
}
