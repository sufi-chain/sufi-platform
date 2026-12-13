using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace SufiChain.SufiPlatform.SufiCMS.Transfer
{
    public class CmsSiteImportResultDto
    {
        public int PagesCreated { get; set; }
        public int PagesSkipped { get; set; }
        public int MediaImported { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    public class CmsStarterSiteDto
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> PageTitles { get; set; } = new List<string>();
    }

    public interface ICmsSiteTransferAppService : IApplicationService
    {
        /// <summary>Zip with manifest.json, pages (all variants), partials, site settings and cms-media files.</summary>
        Task<IRemoteStreamContent> ExportAsync();

        /// <summary>Imports a package as drafts; file IDs are remapped to newly uploaded cms-media files.</summary>
        Task<CmsSiteImportResultDto> ImportAsync(IRemoteStreamContent package);

        Task<List<CmsStarterSiteDto>> GetStarterSitesAsync();

        Task<CmsSiteImportResultDto> InstallStarterSiteAsync(string key);
    }
}
