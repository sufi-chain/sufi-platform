using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.FileManager.FileItems;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;

namespace SufiChain.SufiPlatform.SufiCMS.Media;

[Authorize(CMSPermissions.Media.Default)]
public class CmsMediaAppService : SufiApplicationService, ICmsMediaAppService
{
    protected IFileItemRepository FileItemRepository { get; }
    protected ICmsMediaUsageRepository UsageRepository { get; }
    protected IPageRepository PageRepository { get; }

    public CmsMediaAppService(
        IFileItemRepository fileItemRepository,
        ICmsMediaUsageRepository usageRepository,
        IPageRepository pageRepository)
    {
        FileItemRepository = fileItemRepository;
        UsageRepository = usageRepository;
        PageRepository = pageRepository;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<CmsMediaItemDto>> SearchAsync(SearchCmsMediaInput input)
    {
        var files = await FileItemRepository.SearchAsync(
            keyword: input.Filter,
            structureKey: CMSConsts.MediaStructureKey,
            skipCount: Math.Max(0, input.SkipCount),
            maxResultCount: Math.Clamp(input.MaxResultCount, 1, 100));

        var counts = await UsageRepository.GetPageCountsByFileAsync(files.Select(f => f.Id).ToList());
        return files.Select(f => Map(f, counts)).ToList();
    }

    public virtual async Task<CmsMediaItemDto> GetAsync(Guid fileId)
    {
        var file = await FileItemRepository.FindAsync(fileId);
        if (file == null || !string.Equals(file.StructureKey, CMSConsts.MediaStructureKey, StringComparison.Ordinal))
        {
            throw new Volo.Abp.BusinessException(CMSErrorCodes.MediaFileNotFound);
        }

        var counts = await UsageRepository.GetPageCountsByFileAsync(new List<Guid> { file.Id });
        return Map(file, counts);
    }

    protected static CmsMediaItemDto Map(FileItem f, Dictionary<Guid, int> counts) => new()
    {
        FileId = f.Id,
        Name = f.OriginalName ?? f.Name,
        Url = CmsUrls.Media(f.Id, f.OriginalName ?? f.Name),
        MimeType = f.MimeType,
        Size = f.Size,
        Width = f.Width,
        Height = f.Height,
        Alt = f.Alt,
        Tags = f.Tags.ToList(),
        UsedByPageCount = counts.TryGetValue(f.Id, out var count) ? count : 0,
        CreationTime = f.CreationTime
    };

    public virtual async Task<List<CmsMediaUsageDto>> GetUsageAsync(Guid fileId)
    {
        var usages = await UsageRepository.GetListByFileAsync(fileId);
        var result = new List<CmsMediaUsageDto>();
        foreach (var group in usages.GroupBy(u => u.PageId))
        {
            var page = await PageRepository.FindAsync(group.Key, includeDetails: true);
            if (page == null)
            {
                continue;
            }

            result.AddRange(group.Select(u => new CmsMediaUsageDto
            {
                PageId = page.Id,
                Kind = page.Kind,
                Slug = page.Slug,
                Title = (page.FindVariant(u.Culture) ?? page.GetDefaultVariant()).Title,
                Culture = u.Culture,
                UsageKind = u.Kind
            }));
        }

        return result;
    }

    public virtual Task<Dictionary<Guid, int>> GetUsageCountsAsync(List<Guid> fileIds)
    {
        return UsageRepository.GetPageCountsByFileAsync(fileIds);
    }
}
