using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCMS.Seo
{
    public interface IRedirectAppService : IApplicationService
    {
        Task<List<RedirectRuleDto>> GetRedirectsAsync();
        Task<RedirectRuleDto> CreateRedirectAsync(CreateRedirectRuleDto input);
        Task<RedirectRuleDto> UpdateRedirectAsync(Guid id, UpdateRedirectRuleDto input);
        Task DeleteRedirectAsync(Guid id);
    }

    public interface IRobotsAppService : IApplicationService
    {
        Task<RobotsTxtDto> GetRobotsAsync();
        Task<RobotsTxtDto> UpdateRobotsAsync(UpdateRobotsTxtDto input);
    }

    /// <summary>Admin SEO surface: redirects, robots and an overview of page-level SEO fields.</summary>
    public interface ISeoAppService : IRedirectAppService, IRobotsAppService
    {
        Task<List<PageSeoOverviewDto>> GetPageSeoOverviewAsync();
    }

    public interface IPublicSeoAppService : IApplicationService
    {
        Task<RobotsTxtDto> GetRobotsAsync();
        Task<PublicRedirectRuleDto?> FindRedirectAsync(string fromPath);
        Task<List<SitemapUrlDto>> GetSitemapAsync();

        /// <summary>Indexable entries plus noindex variants, for the public host. The live sitemap stays indexable-only.</summary>
        Task<List<SitemapUrlDto>> GetDeliverySitemapAsync();
    }
}
