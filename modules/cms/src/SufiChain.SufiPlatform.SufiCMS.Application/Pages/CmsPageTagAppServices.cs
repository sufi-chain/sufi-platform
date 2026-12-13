using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCMS.Pages;

[Authorize(CMSPermissions.Pages.Default)]
public class CmsPageTagAppService : SufiApplicationService, ICmsPageTagAppService
{
    protected IPageRepository PageRepository { get; }
    protected ITagRepository TagRepository { get; }
    protected TagManager TagManager { get; }
    protected ITagLinkAppService TagLinkAppService { get; }
    protected CmsPagePublisher Publisher { get; }

    public CmsPageTagAppService(
        IPageRepository pageRepository,
        ITagRepository tagRepository,
        TagManager tagManager,
        ITagLinkAppService tagLinkAppService,
        CmsPagePublisher publisher)
    {
        PageRepository = pageRepository;
        TagRepository = tagRepository;
        TagManager = tagManager;
        TagLinkAppService = tagLinkAppService;
        Publisher = publisher;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<TagDto>> GetTagsAsync(Guid pageId)
    {
        await EnsurePageAsync(pageId);
        return await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
        {
            EntityId = pageId,
            EntityType = CMSConsts.TagLinkEntityType
        });
    }

    public virtual async Task<List<TagDto>> SearchAsync(SearchCmsPageTagsInput input)
    {
        var tags = await TagRepository.SearchAsync(NormalizeScope(input.Scope), input.Filter, CurrentTenant.Id, maxResultCount: Math.Clamp(input.MaxResultCount, 1, 100));
        return tags.Select(Map).ToList();
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task<TagDto> CreateTagAsync(CreateCmsPageTagDto input)
    {
        var scope = NormalizeScope(input.Scope);
        var existing = await TagRepository.FindByNameAsync(scope, input.Name.Trim().ToUpperInvariant(), CurrentTenant.Id);
        if (existing != null)
        {
            return Map(existing);
        }

        var tag = await TagManager.CreateAsync(input.Name, scope, tenantId: CurrentTenant.Id);
        await TagRepository.InsertAsync(tag, autoSave: true);
        return Map(tag);
    }

    [Authorize(CMSPermissions.Pages.Edit)]
    public virtual async Task SyncTagsAsync(Guid pageId, SyncCmsPageTagsInput input)
    {
        var page = await EnsurePageAsync(pageId);
        var scope = NormalizeScope(input.Scope);
        var current = await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
        {
            EntityId = pageId,
            EntityType = CMSConsts.TagLinkEntityType
        });

        var currentIds = current.Where(x => string.Equals(x.Scope, scope, StringComparison.Ordinal)).Select(x => x.Id).ToHashSet();
        var desiredIds = input.TagIds.Distinct().ToHashSet();

        foreach (var tagId in desiredIds.Except(currentIds))
        {
            await TagLinkAppService.AssignAsync(new AssignTagDto { TagId = tagId, EntityId = pageId, EntityType = CMSConsts.TagLinkEntityType });
        }

        foreach (var tagId in currentIds.Except(desiredIds))
        {
            await TagLinkAppService.UnassignAsync(new AssignTagDto { TagId = tagId, EntityId = pageId, EntityType = CMSConsts.TagLinkEntityType });
        }

        if (page.Status == PageStatus.Published)
        {
            await Publisher.PublishChangedAsync(page);
        }
    }

    protected virtual async Task<Page> EnsurePageAsync(Guid pageId)
    {
        return await PageRepository.FindAsync(pageId, includeDetails: false) ?? throw new BusinessException(CMSErrorCodes.PageNotFound);
    }

    protected static string NormalizeScope(string? scope) =>
        string.Equals(scope, CMSConsts.CategoryTagScope, StringComparison.Ordinal) ? CMSConsts.CategoryTagScope : CMSConsts.TagScope;

    protected static TagDto Map(Tag tag) => new()
    {
        Id = tag.Id,
        CreationTime = tag.CreationTime,
        CreatorId = tag.CreatorId,
        LastModificationTime = tag.LastModificationTime,
        LastModifierId = tag.LastModifierId,
        Name = tag.Name,
        Scope = tag.Scope,
        Color = tag.Color
    };
}

[AllowAnonymous]
public class PublicCmsTagAppService : SufiApplicationService, IPublicCmsTagAppService
{
    protected ITagRepository TagRepository { get; }
    protected ITagLinkRepository TagLinkRepository { get; }

    public PublicCmsTagAppService(ITagRepository tagRepository, ITagLinkRepository tagLinkRepository)
    {
        TagRepository = tagRepository;
        TagLinkRepository = tagLinkRepository;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<PublicCmsTagDto>> GetListByScopeAsync(string scope)
    {
        var normalized = string.Equals(scope, CMSConsts.CategoryTagScope, StringComparison.Ordinal) ? CMSConsts.CategoryTagScope : CMSConsts.TagScope;
        var tags = await TagRepository.GetListByScopeAsync(normalized, CurrentTenant.Id);
        var result = new List<PublicCmsTagDto>(tags.Count);
        foreach (var tag in tags.OrderBy(x => x.Name))
        {
            var links = await TagLinkRepository.GetListByTagAsync(tag.Id, CurrentTenant.Id);
            var count = links.Count(x => string.Equals(x.EntityType, CMSConsts.TagLinkEntityType, StringComparison.Ordinal));
            if (count > 0)
            {
                result.Add(new PublicCmsTagDto { Name = tag.Name, Scope = tag.Scope, Color = tag.Color, LinkCount = count });
            }
        }

        return result;
    }
}
