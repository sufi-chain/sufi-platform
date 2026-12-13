using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using SufiChain.SufiPlatform.Tags.Tags;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Tag facade for form records. Delegates to <c>ITagLinkAppService</c> and <c>ITagRepository</c>
/// with EntityType = <c>SufiForms.FormRecord</c>.
/// </summary>
[Authorize(SufiFormsPermissions.Records.Default)]
public class FormRecordTagAppService : SufiApplicationService, IFormRecordTagAppService
{
    protected IFormRecordRepository RecordRepository { get; }
    protected ITagRepository TagRepository { get; }
    protected TagManager TagManager { get; }
    protected ITagLinkAppService TagLinkAppService { get; }

    public FormRecordTagAppService(
        IFormRecordRepository recordRepository,
        ITagRepository tagRepository,
        TagManager tagManager,
        ITagLinkAppService tagLinkAppService)
    {
        RecordRepository = recordRepository;
        TagRepository = tagRepository;
        TagManager = tagManager;
        TagLinkAppService = tagLinkAppService;
        LocalizationResource = typeof(Localization.SufiFormsResource);
    }

    public virtual async Task<List<TagDto>> GetTagsAsync(Guid formRecordId)
    {
        await RecordRepository.GetAsync(formRecordId);

        return await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
        {
            EntityId = formRecordId,
            EntityType = SufiFormsConsts.TagLinkEntityType
        });
    }

    public virtual async Task<List<TagDto>> SearchAsync(SearchFormRecordTagsInput input)
    {
        var tags = await TagRepository.SearchAsync(
            input.Scope,
            input.Filter,
            CurrentTenant.Id,
            maxResultCount: input.MaxResultCount);

        return ObjectMapper.Map<List<Tag>, List<TagDto>>(tags);
    }

    [Authorize(SufiFormsPermissions.Records.Edit)]
    public virtual async Task<TagDto> CreateTagAsync(CreateFormRecordTagDto input)
    {
        var existing = await TagRepository.FindByNameAsync(
            input.Scope,
            input.Name.Trim().ToUpperInvariant(),
            CurrentTenant.Id);

        if (existing != null)
        {
            return ObjectMapper.Map<Tag, TagDto>(existing);
        }

        var tag = await TagManager.CreateAsync(input.Name, input.Scope, tenantId: CurrentTenant.Id);
        await TagRepository.InsertAsync(tag, autoSave: true);
        return ObjectMapper.Map<Tag, TagDto>(tag);
    }

    [Authorize(SufiFormsPermissions.Records.Edit)]
    public virtual async Task SyncTagsAsync(Guid formRecordId, SyncFormRecordTagsInput input)
    {
        await RecordRepository.GetAsync(formRecordId);

        var currentTags = await TagLinkAppService.GetTagsByEntityAsync(new EntityTagQueryInput
        {
            EntityId = formRecordId,
            EntityType = SufiFormsConsts.TagLinkEntityType
        });

        var currentScopeTagIds = currentTags
            .Where(x => string.Equals(x.Scope, input.Scope, StringComparison.Ordinal))
            .Select(x => x.Id)
            .ToHashSet();

        var desiredTagIds = input.TagIds.Distinct().ToHashSet();

        foreach (var tagId in desiredTagIds.Except(currentScopeTagIds))
        {
            await TagLinkAppService.AssignAsync(new AssignTagDto
            {
                TagId = tagId,
                EntityId = formRecordId,
                EntityType = SufiFormsConsts.TagLinkEntityType
            });
        }

        foreach (var tagId in currentScopeTagIds.Except(desiredTagIds))
        {
            await TagLinkAppService.UnassignAsync(new AssignTagDto
            {
                TagId = tagId,
                EntityId = formRecordId,
                EntityType = SufiFormsConsts.TagLinkEntityType
            });
        }
    }
}
