using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Inbox;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IInboxCategoryTagService))]
public class TagsManagementInboxCategoryTagService : IInboxCategoryTagService, ITransientDependency
{
    protected ITagRepository TagRepository { get; }
    protected ITagLinkRepository TagLinkRepository { get; }
    protected TagManager TagManager { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ILogger<TagsManagementInboxCategoryTagService> Logger { get; }

    public TagsManagementInboxCategoryTagService(
        ITagRepository tagRepository,
        ITagLinkRepository tagLinkRepository,
        TagManager tagManager,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator,
        ILogger<TagsManagementInboxCategoryTagService> logger)
    {
        TagRepository = tagRepository;
        TagLinkRepository = tagLinkRepository;
        TagManager = tagManager;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
        Logger = logger;
    }

    public virtual async Task EnsureCategoryAsync(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        try
        {
            await GetOrCreateTagAsync(category);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to ensure inbox category tag '{Category}'.", category);
        }
    }

    public virtual async Task LinkCategoryAsync(Guid notificationId, string category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return;
        }

        var tag = await GetOrCreateTagAsync(category);
        var exists = await TagLinkRepository.ExistsAsync(
            tag.Id,
            InboxNotificationConsts.TagEntityType,
            notificationId,
            CurrentTenant.Id);

        if (exists)
        {
            return;
        }

        var link = new TagLink(
            GuidGenerator.Create(),
            tag.Id,
            InboxNotificationConsts.TagEntityType,
            notificationId,
            CurrentTenant.Id);

        await TagLinkRepository.InsertAsync(link, autoSave: true);
    }

    protected virtual async Task<Tag> GetOrCreateTagAsync(string category)
    {
        var normalizedName = category.Trim().ToUpperInvariant();
        var tag = await TagRepository.FindByNameAsync(InboxNotificationConsts.TagScope, normalizedName, CurrentTenant.Id);
        if (tag != null)
        {
            return tag;
        }

        tag = await TagManager.CreateAsync(category, InboxNotificationConsts.TagScope, tenantId: CurrentTenant.Id);
        await TagRepository.InsertAsync(tag, autoSave: true);
        return tag;
    }
}
