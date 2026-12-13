using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCMS.Caching;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.EventBus.Distributed;

namespace SufiChain.SufiPlatform.SufiCMS.Seo;

[Authorize(CMSPermissions.Seo.Default)]
public class SeoAppService : SufiApplicationService, ISeoAppService
{
    public const string DefaultRobotsBody = "User-agent: *\nAllow: /\n";

    protected IRedirectRuleRepository RedirectRepository { get; }
    protected IRobotsTxtRepository RobotsRepository { get; }
    protected IPageRepository PageRepository { get; }
    protected IDistributedEventBus DistributedEventBus { get; }

    public SeoAppService(
        IRedirectRuleRepository redirectRepository,
        IRobotsTxtRepository robotsRepository,
        IPageRepository pageRepository,
        IDistributedEventBus distributedEventBus)
    {
        RedirectRepository = redirectRepository;
        RobotsRepository = robotsRepository;
        PageRepository = pageRepository;
        DistributedEventBus = distributedEventBus;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<PageSeoOverviewDto>> GetPageSeoOverviewAsync()
    {
        var pages = (await PageRepository.GetFilteredListAsync(new PageListFilter { Kind = PageKind.Page, IsSectionTemplate = false }, "slug"))
            .Concat(await PageRepository.GetFilteredListAsync(new PageListFilter { Kind = PageKind.Post }, "slug"));

        return pages
            .SelectMany(p => p.Variants.Select(v => new PageSeoOverviewDto
            {
                PageId = p.Id,
                Kind = p.Kind,
                Slug = p.Slug,
                Culture = v.Culture,
                Title = CmsSeedTitles.Localize(L, v.Title),
                MetaTitle = v.MetaTitle,
                MetaDescription = v.MetaDescription,
                HasOgImage = v.OgImageFileId.HasValue || v.CoverImageFileId.HasValue,
                CanonicalUrl = v.CanonicalUrl,
                NoIndex = v.NoIndex,
                IsPublished = v.IsPublished && p.Status == PageStatus.Published
            }))
            .ToList();
    }

    public virtual async Task<List<RedirectRuleDto>> GetRedirectsAsync()
    {
        var rules = await RedirectRepository.GetListAsync();
        return rules.OrderBy(x => x.FromPath).Select(x => ObjectMapper.Map<RedirectRule, RedirectRuleDto>(x)).ToList();
    }

    [Authorize(CMSPermissions.Seo.ManageRedirects)]
    public virtual async Task<RedirectRuleDto> CreateRedirectAsync(CreateRedirectRuleDto input)
    {
        if (await RedirectRepository.FindByFromPathAsync(input.FromPath, CurrentTenant.Id) != null)
        {
            throw new BusinessException(CMSErrorCodes.RedirectRuleAlreadyExists).WithData("FromPath", input.FromPath);
        }

        var rule = new RedirectRule(GuidGenerator.Create(), input.FromPath, input.ToPath, input.Type, CurrentTenant.Id);
        rule.SetWindow(input.StartsAt, input.EndsAt);
        await RedirectRepository.InsertAsync(rule, autoSave: true);
        await PublishRedirectChangedAsync(rule.FromPath);
        return ObjectMapper.Map<RedirectRule, RedirectRuleDto>(rule);
    }

    [Authorize(CMSPermissions.Seo.ManageRedirects)]
    public virtual async Task<RedirectRuleDto> UpdateRedirectAsync(Guid id, UpdateRedirectRuleDto input)
    {
        var rule = await RedirectRepository.GetAsync(id);
        rule.SetTarget(input.ToPath, input.Type);
        rule.SetWindow(input.StartsAt, input.EndsAt);
        if (input.IsActive)
        {
            rule.Activate();
        }
        else
        {
            rule.Deactivate();
        }

        await RedirectRepository.UpdateAsync(rule, autoSave: true);
        await PublishRedirectChangedAsync(rule.FromPath);
        return ObjectMapper.Map<RedirectRule, RedirectRuleDto>(rule);
    }

    [Authorize(CMSPermissions.Seo.ManageRedirects)]
    public virtual async Task DeleteRedirectAsync(Guid id)
    {
        var rule = await RedirectRepository.GetAsync(id);
        await RedirectRepository.DeleteAsync(rule);
        await PublishRedirectChangedAsync(rule.FromPath);
    }

    [Authorize(CMSPermissions.Seo.ManageRobots)]
    public virtual async Task<RobotsTxtDto> GetRobotsAsync()
    {
        var robots = await RobotsRepository.GetAsync(CurrentTenant.Id);
        return robots == null
            ? new RobotsTxtDto { Body = DefaultRobotsBody, IsSystem = true }
            : ObjectMapper.Map<RobotsTxt, RobotsTxtDto>(robots);
    }

    [Authorize(CMSPermissions.Seo.ManageRobots)]
    public virtual async Task<RobotsTxtDto> UpdateRobotsAsync(UpdateRobotsTxtDto input)
    {
        var robots = await RobotsRepository.GetAsync(CurrentTenant.Id);
        if (robots == null)
        {
            robots = new RobotsTxt(GuidGenerator.Create(), input.Body, CurrentTenant.Id);
            await RobotsRepository.InsertAsync(robots, autoSave: true);
        }
        else
        {
            robots.SetBody(input.Body);
            await RobotsRepository.UpdateAsync(robots, autoSave: true);
        }

        await PublishChangedAsync(CMSCacheBuckets.Seo, CMSCacheBuckets.Robots);
        return ObjectMapper.Map<RobotsTxt, RobotsTxtDto>(robots);
    }

    protected virtual Task PublishRedirectChangedAsync(string route) =>
        PublishChangedAsync(CMSCacheBuckets.Seo, CMSCacheBuckets.Sitemap, CMSCacheBuckets.Redirect(route));

    protected virtual Task PublishChangedAsync(params string[] buckets)
    {
        return DistributedEventBus.PublishAsync(new SufiCMSContentChangedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = CurrentTenant.Id,
            OccurredAt = Clock.Now,
            Buckets = buckets.ToList()
        });
    }
}
