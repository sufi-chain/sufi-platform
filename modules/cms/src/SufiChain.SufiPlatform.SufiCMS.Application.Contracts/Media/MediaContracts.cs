using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Media
{
    public class CmsMediaItemDto
    {
        public Guid FileId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public long Size { get; set; }
        public int? Width { get; set; }
        public int? Height { get; set; }
        public string? Alt { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
        public int UsedByPageCount { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public class SearchCmsMediaInput
    {
        public string? Filter { get; set; }
        public int SkipCount { get; set; }
        public int MaxResultCount { get; set; } = 30;
    }

    public class CmsMediaUsageDto
    {
        public Guid PageId { get; set; }
        public PageKind Kind { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Culture { get; set; } = string.Empty;
        public CmsMediaUsageKind UsageKind { get; set; }
    }

    public interface ICmsMediaAppService : IApplicationService
    {
        Task<List<CmsMediaItemDto>> SearchAsync(SearchCmsMediaInput input);
        Task<CmsMediaItemDto> GetAsync(Guid fileId);
        Task<List<CmsMediaUsageDto>> GetUsageAsync(Guid fileId);
        Task<Dictionary<Guid, int>> GetUsageCountsAsync(List<Guid> fileIds);
    }

    public class CmsMediaContentDto
    {
        public Guid FileId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public byte[] Content { get; set; } = Array.Empty<byte>();
        public DateTime? LastModified { get; set; }
    }

    /// <summary>Anonymous reads of files in the <c>cms-media</c> structure only (served at <c>/cms/media/{id}</c>).</summary>
    public interface IPublicCmsMediaAppService : IApplicationService
    {
        Task<CmsMediaContentDto?> GetAsync(Guid fileId);
    }
}
