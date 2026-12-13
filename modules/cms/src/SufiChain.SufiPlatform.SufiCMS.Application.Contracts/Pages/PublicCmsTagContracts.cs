using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Pages
{
    public class PublicCmsTagDto
    {
        public string Name { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public string? Color { get; set; }

        /// <summary>Number of page links for this tag (used for visual weight).</summary>
        public int LinkCount { get; set; }
    }

    /// <summary>Anonymous public reads for CMS tag clouds (the Tags module stays admin-authorized).</summary>
    public interface IPublicCmsTagAppService : IApplicationService
    {
        Task<List<PublicCmsTagDto>> GetListByScopeAsync(string scope);
    }
}
