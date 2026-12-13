using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Blocks;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

/// <summary>
/// Headless delivery API. Published content is anonymous (tenant from host, <c>__tenant</c> header or cookie).
/// <c>preview=true</c> serves drafts to signed-in editors or to clients holding <see cref="CmsDeliveryConsts.PreviewScope"/>.
/// Client tokens are rejected only when <see cref="SufiCMSDeliveryOptions.RequireReadScopeForClientTokens"/> is on.
/// </summary>
[AllowAnonymous]
[Area(CMSConsts.ModuleName)]
[RemoteService(Name = CMSConsts.ModuleName)]
[Route(CmsDeliveryConsts.RoutePrefix)]
public class CmsDeliveryController : SufiControllerBase, IAsyncActionFilter
{
    private static readonly Regex RootRelativeCmsUrl = new(
        @"(?<=[""'(\s,])/cms/(?<kind>media|assets)/",
        RegexOptions.Compiled);

    private readonly IPublicCmsAppService _publicCms;
    private readonly ICmsPreviewAppService _preview;
    private readonly IPublicCmsTagAppService _tags;
    private readonly ICmsDeliveryAppService _delivery;
    private readonly ICmsPublicHostGate _hosts;
    private readonly IHostEnvironment _environment;
    private readonly SufiCMSDeliveryOptions _options;

    public CmsDeliveryController(
        IPublicCmsAppService publicCms,
        ICmsPreviewAppService preview,
        IPublicCmsTagAppService tags,
        ICmsDeliveryAppService delivery,
        ICmsPublicHostGate hosts,
        IHostEnvironment environment,
        IOptions<SufiCMSDeliveryOptions> options)
    {
        _publicCms = publicCms;
        _preview = preview;
        _tags = tags;
        _delivery = delivery;
        _hosts = hosts;
        _environment = environment;
        _options = options.Value;
    }

    [NonAction]
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (_options.RequireReadScopeForClientTokens
            && CmsDeliveryAccess.DenyClient(
                CurrentUser.IsAuthenticated || User.Identity?.IsAuthenticated == true,
                CurrentUser.Id.HasValue,
                CmsDeliveryAccess.ReadScopes(User.Claims)))
        {
            context.Result = Forbid();
            return;
        }

        var host = context.HttpContext.Request.Query["host"].FirstOrDefault();
        using var hold = await _hosts.OpenAsync(string.IsNullOrWhiteSpace(host) ? null : host);
        using var tenant = hold.Activate(CurrentTenant);
        if (hold.Reject && !IsResolve(context))
        {
            context.Result = new NotFoundResult();
            return;
        }

        await next();

        if (Response.HasStarted)
        {
            return;
        }

        try
        {
            var stamp = (await _delivery.GetStampAsync(host)).Stamp;
            if (!string.IsNullOrEmpty(stamp))
            {
                Response.Headers[CmsDeliveryConsts.StampHeader] = stamp;
            }
        }
        catch (Exception)
        {
            // A failed stamp lookup must not turn a successful body into an error.
        }
    }

    [HttpGet("site")]
    public virtual async Task<ActionResult<CmsDeliverySiteDto>> GetSiteAsync([FromQuery] string? culture, [FromQuery] bool preview = false)
    {
        if (preview && PreviewDenied() is { } denied)
        {
            return denied;
        }

        var site = preview ? await _preview.GetDraftSiteAsync() : await _publicCms.GetSiteAsync();
        site.CssUrl = Absolute(site.CssUrl);
        site.JsUrl = Absolute(site.JsUrl);
        site.DeliveryCorsOrigins = new List<string>();
        await SetCacheAsync(preview);
        return new CmsDeliverySiteDto { Site = site, Navigation = await _publicCms.GetNavigationAsync(culture) };
    }

    [HttpGet("pages")]
    public virtual async Task<PagedResultDto<CmsPostSummaryDto>> GetPagesAsync([FromQuery] string? culture, [FromQuery] int skipCount = 0, [FromQuery] int maxResultCount = 20)
    {
        await SetCacheAsync(false);
        return AbsoluteList(await _publicCms.GetPostsAsync(new GetPublishedPostsInput
        {
            Kind = PageKind.Page,
            Culture = culture,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        }));
    }

    [HttpGet("pages/{slug}")]
    public virtual Task<ActionResult<CmsPublishedPageDto>> GetPageAsync(string slug, [FromQuery] string? culture, [FromQuery] bool renderBlocks = false, [FromQuery] bool preview = false)
    {
        return GetContentAsync(PageKind.Page, slug, culture, renderBlocks, preview);
    }

    [HttpGet("posts")]
    public virtual async Task<PagedResultDto<CmsPostSummaryDto>> GetPostsAsync(
        [FromQuery] string? culture,
        [FromQuery] string? tag,
        [FromQuery] string? category,
        [FromQuery] int skipCount = 0,
        [FromQuery] int maxResultCount = 10)
    {
        await SetCacheAsync(false);
        return AbsoluteList(await _publicCms.GetPostsAsync(new GetPublishedPostsInput
        {
            Kind = PageKind.Post,
            Culture = culture,
            Tag = tag,
            Category = category,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        }));
    }

    [HttpGet("blog")]
    public virtual Task<PagedResultDto<CmsPostSummaryDto>> GetBlogAsync(
        [FromQuery] string? culture,
        [FromQuery] string? tag,
        [FromQuery] string? category,
        [FromQuery] int skipCount = 0,
        [FromQuery] int maxResultCount = 10)
    {
        return GetPostsAsync(culture, tag, category, skipCount, maxResultCount);
    }

    [HttpGet("categories/{name}")]
    public virtual Task<PagedResultDto<CmsPostSummaryDto>> GetCategoryAsync(
        string name,
        [FromQuery] string? culture,
        [FromQuery] int skipCount = 0,
        [FromQuery] int maxResultCount = 10)
    {
        return GetPostsAsync(culture, tag: null, category: name, skipCount, maxResultCount);
    }

    [HttpGet("posts/{slug}")]
    public virtual Task<ActionResult<CmsPublishedPageDto>> GetPostAsync(string slug, [FromQuery] string? culture, [FromQuery] bool renderBlocks = false, [FromQuery] bool preview = false)
    {
        return GetContentAsync(PageKind.Post, slug, culture, renderBlocks, preview);
    }

    [HttpGet("tags")]
    public virtual async Task<List<PublicCmsTagDto>> GetTagsAsync([FromQuery] string? scope)
    {
        await SetCacheAsync(false);
        return await _tags.GetListByScopeAsync(string.IsNullOrWhiteSpace(scope) ? CMSConsts.TagScope : scope!);
    }

    [HttpGet("search")]
    public virtual async Task<PagedResultDto<CmsSearchResultDto>> SearchAsync([FromQuery] string q, [FromQuery] string? culture, [FromQuery] int skipCount = 0, [FromQuery] int maxResultCount = 10)
    {
        await SetCacheAsync(false);
        return await _publicCms.SearchAsync(new CmsSearchInput { Query = q, Culture = culture, SkipCount = skipCount, MaxResultCount = maxResultCount });
    }

    [HttpGet("resolve")]
    public virtual async Task<ActionResult<CmsDeliveryResolutionDto>> ResolveAsync(
        [FromQuery] string? host,
        [FromQuery] string? path,
        [FromQuery] string? culture,
        [FromQuery] string? q,
        [FromQuery] int skipCount = 0,
        [FromQuery] int maxResultCount = 10)
    {
        var resolution = await _delivery.ResolveAsync(new CmsDeliveryResolveInput
        {
            Host = host,
            Path = path,
            Culture = culture,
            Query = q,
            SkipCount = skipCount,
            MaxResultCount = maxResultCount
        });
        Absolutize(resolution);
        return await StampResultAsync(resolution, host);
    }

    [HttpGet("bundle")]
    public virtual async Task<ActionResult<CmsDeliveryBundleDto>> GetBundleAsync([FromQuery] string? culture, [FromQuery] string? host = null)
    {
        try
        {
            var bundle = await _delivery.GetBundleAsync(culture, host);
            Absolutize(bundle);
            return await StampResultAsync(bundle, host);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("stamp")]
    public virtual async Task<ActionResult<CmsDeliveryStampDto>> GetDeliveryStampAsync([FromQuery] string? host = null)
    {
        try
        {
            var stamp = await _delivery.GetStampAsync(host);
            return await StampResultAsync(stamp, host);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("robots")]
    public virtual async Task<ActionResult<CmsDeliveryRobotsDto>> GetRobotsAsync([FromQuery] string? host)
    {
        try
        {
            var robots = await _delivery.GetRobotsAsync(host, _environment.EnvironmentName);
            return await StampResultAsync(robots, host);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("sitemap")]
    public virtual async Task<ActionResult<CmsDeliverySitemapDto>> GetDeliverySitemapAsync([FromQuery] string? host)
    {
        try
        {
            var sitemap = await _delivery.GetSitemapAsync(host);
            return await StampResultAsync(sitemap, host);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    protected virtual async Task<ActionResult<CmsPublishedPageDto>> GetContentAsync(PageKind kind, string slug, string? culture, bool renderBlocks, bool preview)
    {
        if (preview && PreviewDenied() is { } denied)
        {
            return denied;
        }

        var input = new GetPublishedPageInput { Slug = slug, Kind = kind, Culture = culture };
        var page = preview ? await _preview.GetDraftBySlugAsync(input) : await _publicCms.GetPageAsync(input);
        if (page == null)
        {
            return NotFound();
        }

        // Rendered blocks (latest posts, menus) change without the page hash changing.
        if (!preview && !renderBlocks && !string.IsNullOrEmpty(page.Hash))
        {
            var etag = "\"" + page.Hash + "\"";
            if (Request.Headers.IfNoneMatch.ToString() == etag)
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            Response.Headers.ETag = etag;
        }

        page.Blocks = CmsBlockMarkup.Find(page.Html).ToList();
        if (renderBlocks && page.Blocks.Count > 0 && HttpContext.RequestServices.GetService<ICmsBlockHtmlRenderer>() is { } renderer)
        {
            page.Html = await renderer.RenderAsync(page.Html, new CmsBlockRenderContext
            {
                Site = preview ? await _preview.GetDraftSiteAsync() : await _publicCms.GetSiteAsync(),
                Page = page,
                Culture = page.Culture,
                RequestPath = page.Url,
                IsPreview = preview
            });

            // Interactive blocks cannot render outside a Blazor page; their tags stay for the client.
            page.Blocks = CmsBlockMarkup.Find(page.Html).ToList();
        }

        page.Html = AbsoluteContent(page.Html)!;
        page.Css = AbsoluteContent(page.Css);
        page.CssUrl = Absolute(page.CssUrl);
        page.JsUrl = Absolute(page.JsUrl);
        page.CoverImageUrl = Absolute(page.CoverImageUrl);
        page.OgImageUrl = Absolute(page.OgImageUrl);
        await SetCacheAsync(preview);
        return page;
    }

    /// <summary>Editors (user tokens) are checked by the preview service permission; client tokens also need the preview scope.</summary>
    protected virtual ActionResult? PreviewDenied()
    {
        if (!CurrentUser.IsAuthenticated && User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized();
        }

        if (CurrentUser.Id.HasValue)
        {
            return null;
        }

        var scopes = User.FindAll("scope").Concat(User.FindAll("oi_scp"))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return scopes.Contains(CmsDeliveryConsts.PreviewScope, StringComparer.Ordinal) ? null : Forbid();
    }

    protected virtual async Task SetCacheAsync(bool noStore, string? host = null)
    {
        if (noStore)
        {
            Response.Headers.CacheControl = "no-store";
            return;
        }

        try
        {
            var stamp = await _delivery.GetStampAsync(host);
            Response.Headers.CacheControl = CmsScheduleFreshness.CacheControl(
                CmsScheduleFreshness.PublishedMaxAgeSeconds,
                Clock.Now,
                stamp.NextScheduleBoundary);
        }
        catch (EntityNotFoundException)
        {
            Response.Headers.CacheControl = "no-store";
        }
    }

    protected virtual PagedResultDto<CmsPostSummaryDto> AbsoluteList(PagedResultDto<CmsPostSummaryDto> result)
    {
        foreach (var item in result.Items)
        {
            item.CoverImageUrl = Absolute(item.CoverImageUrl);
        }

        return result;
    }

    protected virtual string? Absolute(string? url)
    {
        return string.IsNullOrEmpty(url) || !url.StartsWith("/", StringComparison.Ordinal) || url.StartsWith("//", StringComparison.Ordinal)
            ? url
            : BaseUrl() + url;
    }

    protected virtual string? AbsoluteContent(string? content)
    {
        return string.IsNullOrEmpty(content)
            ? content
            : RootRelativeCmsUrl.Replace(content, m => BaseUrl() + "/cms/" + m.Groups["kind"].Value + "/");
    }

    protected virtual string BaseUrl() => $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

    protected virtual async Task<ActionResult<T>> StampResultAsync<T>(T body, string? host = null)
    {
        CmsDeliveryStampDto? current = null;
        try
        {
            current = await _delivery.GetStampAsync(host);
        }
        catch (EntityNotFoundException)
        {
            Response.Headers.CacheControl = "no-store";
            return body;
        }

        if (!string.IsNullOrEmpty(current.Stamp))
        {
            var etag = "\"" + current.Stamp + "\"";
            Response.Headers.ETag = etag;
            if (Request.Headers.IfNoneMatch.ToString() == etag)
            {
                Response.Headers.CacheControl = CmsScheduleFreshness.CacheControl(
                    CmsScheduleFreshness.PublishedMaxAgeSeconds,
                    Clock.Now,
                    current.NextScheduleBoundary);
                return StatusCode(StatusCodes.Status304NotModified);
            }
        }

        Response.Headers.CacheControl = CmsScheduleFreshness.CacheControl(
            CmsScheduleFreshness.PublishedMaxAgeSeconds,
            Clock.Now,
            current.NextScheduleBoundary);
        return body;
    }

    protected static bool IsResolve(ActionExecutingContext context)
    {
        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        return path.EndsWith("/resolve", StringComparison.OrdinalIgnoreCase);
    }

    protected virtual void Absolutize(CmsDeliveryResolutionDto resolution)
    {
        AbsolutizePage(resolution.Page);
        if (resolution.Listing == null)
        {
            return;
        }

        foreach (var item in resolution.Listing.Items)
        {
            item.CoverImageUrl = Absolute(item.CoverImageUrl);
        }
    }

    protected virtual void Absolutize(CmsDeliveryBundleDto bundle)
    {
        bundle.Site.CssUrl = Absolute(bundle.Site.CssUrl);
        bundle.Site.JsUrl = Absolute(bundle.Site.JsUrl);
        bundle.Theme.CssUrl = Absolute(bundle.Theme.CssUrl);
        bundle.Theme.JsUrl = Absolute(bundle.Theme.JsUrl);
        AbsolutizePage(bundle.Header);
        AbsolutizePage(bundle.Footer);
        AbsolutizePage(bundle.NotFoundPage);
        AbsolutizePage(bundle.ErrorPage);
        foreach (var layout in bundle.Layouts)
        {
            layout.Html = AbsoluteContent(layout.Html) ?? string.Empty;
            layout.Css = AbsoluteContent(layout.Css);
        }
    }

    protected virtual void AbsolutizePage(CmsPublishedPageDto? page)
    {
        if (page == null)
        {
            return;
        }

        page.Blocks = CmsBlockMarkup.Find(page.Html).ToList();
        page.Html = AbsoluteContent(page.Html)!;
        page.Css = AbsoluteContent(page.Css);
        page.CssUrl = Absolute(page.CssUrl);
        page.JsUrl = Absolute(page.JsUrl);
        page.CoverImageUrl = Absolute(page.CoverImageUrl);
        page.OgImageUrl = Absolute(page.OgImageUrl);
    }
}
