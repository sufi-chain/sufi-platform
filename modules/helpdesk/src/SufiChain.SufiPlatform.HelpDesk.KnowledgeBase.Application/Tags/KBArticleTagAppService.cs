using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Tags.Caching;
using SufiChain.SufiPlatform.Tags.Settings;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp;
using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Tags;

[Authorize(KnowledgeBasePermissions.Articles.Default)]
public class KBArticleTagAppService : SufiApplicationService, IKBArticleTagAppService
{
    private readonly IKBArticleRepository _articleRepository;
    private readonly ITagRepository _tagRepository;
    private readonly TagManager _tagManager;
    private readonly ITagLinkRepository _tagLinkRepository;

    public KBArticleTagAppService(
        IKBArticleRepository articleRepository,
        ITagRepository tagRepository,
        TagManager tagManager,
        ITagLinkRepository tagLinkRepository)
    {
        _articleRepository = articleRepository;
        _tagRepository = tagRepository;
        _tagManager = tagManager;
        _tagLinkRepository = tagLinkRepository;
    }

    public virtual async Task<List<TagDto>> SearchAsync(SearchKBArticleTagsInput input)
    {
        var tags = await _tagRepository.SearchAsync(
            KBArticleTagConsts.TagScope,
            input.Filter,
            CurrentTenant.Id,
            maxResultCount: input.MaxResultCount);

        return ObjectMapper.Map<List<Tag>, List<TagDto>>(tags);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Edit)]
    public virtual async Task<TagDto> CreateTagAsync(CreateKBArticleTagDto input)
    {
        var existing = await _tagRepository.FindByNameAsync(
            KBArticleTagConsts.TagScope,
            input.Name.Trim().ToUpperInvariant(),
            CurrentTenant.Id);

        if (existing != null)
        {
            return ObjectMapper.Map<Tag, TagDto>(existing);
        }

        var tag = await _tagManager.CreateAsync(input.Name, KBArticleTagConsts.TagScope, tenantId: CurrentTenant.Id);
        await _tagRepository.InsertAsync(tag, autoSave: true);
        return ObjectMapper.Map<Tag, TagDto>(tag);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Edit)]
    public virtual async Task SyncTagsAsync(Guid articleId, SyncKBArticleTagsInput input)
    {
        await EnsureArticleAccessAsync(articleId);

        var links = await _tagLinkRepository.GetListByEntityAsync(
            KBArticleTagConsts.EntityType,
            articleId,
            CurrentTenant.Id);
        var desiredTagIds = input.TagIds.Distinct().ToHashSet();
        var currentTagIds = links.Select(link => link.TagId).ToHashSet();
        if (desiredTagIds.SetEquals(currentTagIds))
        {
            return;
        }

        foreach (var tagId in desiredTagIds.Except(currentTagIds))
        {
            await LinkTagAsync(articleId, tagId, links.Count + desiredTagIds.Count);
        }

        foreach (var tagId in currentTagIds.Except(desiredTagIds))
        {
            var target = links.FirstOrDefault(link => link.TagId == tagId);
            if (target != null)
            {
                await _tagLinkRepository.DeleteAsync(target, autoSave: true);
            }
        }

        await ClearTagCacheAsync(articleId);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Edit)]
    public virtual async Task AssignAsync(Guid articleId, Guid tagId)
    {
        await EnsureArticleAccessAsync(articleId);
        var links = await _tagLinkRepository.GetListByEntityAsync(
            KBArticleTagConsts.EntityType,
            articleId,
            CurrentTenant.Id);
        await LinkTagAsync(articleId, tagId, links.Count);
        await ClearTagCacheAsync(articleId);
    }

    [Authorize(KnowledgeBasePermissions.Articles.Edit)]
    public virtual async Task UnassignAsync(Guid articleId, Guid tagId)
    {
        await EnsureArticleAccessAsync(articleId);
        var links = await _tagLinkRepository.GetListByEntityAsync(
            KBArticleTagConsts.EntityType,
            articleId,
            CurrentTenant.Id);
        var target = links.FirstOrDefault(link => link.TagId == tagId);
        if (target != null)
        {
            await _tagLinkRepository.DeleteAsync(target, autoSave: true);
            await ClearTagCacheAsync(articleId);
        }
    }

    public virtual async Task<List<TagDto>> GetTagsAsync(Guid articleId)
    {
        await EnsureArticleAccessAsync(articleId);

        var links = await _tagLinkRepository.GetListByEntityAsync(
            KBArticleTagConsts.EntityType,
            articleId,
            CurrentTenant.Id);
        var tags = new List<TagDto>();
        foreach (var link in links)
        {
            var tag = await _tagRepository.FindAsync(link.TagId);
            if (tag == null)
            {
                continue;
            }

            tags.Add(new TagDto
            {
                Id = tag.Id,
                Name = tag.Name,
                Scope = tag.Scope,
                Color = tag.Color
            });
        }

        return tags;
    }

    protected virtual async Task LinkTagAsync(Guid articleId, Guid tagId, int existingCount)
    {
        var tag = await _tagRepository.FindAsync(tagId);
        if (tag == null)
        {
            throw new BusinessException(TagsErrorCodes.TagNotFound).WithData("TagId", tagId);
        }

        tag.EnsureClassification();
        if (await _tagLinkRepository.ExistsAsync(tagId, KBArticleTagConsts.EntityType, articleId, CurrentTenant.Id))
        {
            return;
        }

        var policyProvider = LazyServiceProvider.LazyGetService<ITagsPolicyProvider>();
        var max = policyProvider == null ? 10 : (await policyProvider.GetAsync()).MaxTagsPerEntity;
        if (existingCount >= max)
        {
            throw new BusinessException(TagsErrorCodes.MaxTagsPerEntityExceeded)
                .WithData("MaxTagsPerEntity", max);
        }

        var link = new TagLink(GuidGenerator.Create(), tagId, KBArticleTagConsts.EntityType, articleId, CurrentTenant.Id);
        await _tagLinkRepository.InsertAsync(link, autoSave: true);
    }

    protected virtual async Task ClearTagCacheAsync(Guid articleId)
    {
        var cache = LazyServiceProvider.LazyGetService<IDistributedCache<TagLinkCacheItem>>();
        if (cache == null)
        {
            return;
        }

        await cache.RemoveAsync(
            TagLinkCacheItem.CreateEntityTagsCacheKey(KBArticleTagConsts.EntityType, articleId),
            considerUow: true);
    }

    protected virtual async Task EnsureArticleAccessAsync(Guid articleId)
    {
        var article = await _articleRepository.GetAsync(articleId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);
    }
}
