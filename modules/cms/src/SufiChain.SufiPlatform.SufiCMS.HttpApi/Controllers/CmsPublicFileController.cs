using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Media;
using Volo.Abp;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Controllers;

/// <summary>Published CSS/JS assets (content-hashed, immutable) and cms-media files.</summary>
[RemoteService(false)]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("cms")]
public class CmsPublicFileController : SufiControllerBase
{
    private const string ImmutableCache = "public, max-age=31536000, immutable";
    private const string MediaCache = "public, max-age=604800";

    // SVG may carry script; served standalone it must not execute or load anything.
    private const string SvgPolicy = "default-src 'none'; style-src 'unsafe-inline'; img-src data:; sandbox";

    private readonly IPublicCmsAppService _publicCms;
    private readonly IPublicCmsMediaAppService _media;
    private readonly ICmsPublicHostGate _hosts;
    private readonly ICurrentTenant _currentTenant;

    public CmsPublicFileController(
        IPublicCmsAppService publicCms,
        IPublicCmsMediaAppService media,
        ICmsPublicHostGate hosts,
        ICurrentTenant currentTenant)
    {
        _publicCms = publicCms;
        _media = media;
        _hosts = hosts;
        _currentTenant = currentTenant;
    }

    [HttpGet("assets/site/{file}")]
    [HttpHead("assets/site/{file}")]
    public virtual Task<IActionResult> GetSiteAssetAsync(string file, [FromQuery] string? host) =>
        ReadAssetAsync(host, file, (hash, extension) => _publicCms.GetSiteAssetAsync(hash, extension));

    [HttpGet("assets/page/{variantId:guid}/{file}")]
    [HttpHead("assets/page/{variantId:guid}/{file}")]
    public virtual Task<IActionResult> GetPageAssetAsync(Guid variantId, string file, [FromQuery] string? host) =>
        ReadAssetAsync(host, file, (hash, extension) => _publicCms.GetPageAssetAsync(variantId, hash, extension));

    /// <summary>
    /// A public host names itself with <paramref name="host"/>. That name is resolved through the
    /// verified domain map, the same way a stylesheet is. A missing host keeps the console request's
    /// tenant. The method does not read <c>__tenant</c>.
    /// </summary>
    [HttpGet("media/{fileId:guid}/{name?}")]
    [HttpHead("media/{fileId:guid}/{name?}")]
    public virtual async Task<IActionResult> GetMediaAsync(Guid fileId, string? name, [FromQuery] string? host)
    {
        if (!string.IsNullOrWhiteSpace(host))
        {
            using var hold = await _hosts.OpenAssetAsync(host);
            if (hold.Reject)
            {
                return NotFound();
            }

            using var tenant = hold.Activate(_currentTenant);
            return await MediaFileAsync(fileId);
        }

        return await MediaFileAsync(fileId);
    }

    protected virtual async Task<IActionResult> MediaFileAsync(Guid fileId)
    {
        var etag = "\"" + fileId.ToString("N") + "\"";
        if (Request.Headers.IfNoneMatch.ToString() == etag)
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        var media = await _media.GetAsync(fileId);
        if (media == null)
        {
            return NotFound();
        }

        var mime = CmsPublicFont.ContentType(media.FileName, media.MimeType);
        Response.Headers.CacheControl = MediaCache;
        Response.Headers.ETag = etag;
        Response.Headers.XContentTypeOptions = "nosniff";
        if (mime.StartsWith("image/svg", StringComparison.OrdinalIgnoreCase))
        {
            Response.Headers.ContentSecurityPolicy = SvgPolicy;
        }

        var inline = mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                     || mime.StartsWith("video/", StringComparison.OrdinalIgnoreCase)
                     || mime.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
                     || mime.StartsWith("font/", StringComparison.OrdinalIgnoreCase);
        return inline
            ? File(media.Content, mime)
            : File(media.Content, mime, media.FileName);
    }

    /// <summary>
    /// A public host names itself with <paramref name="host"/>. That name is resolved through the
    /// verified domain map. A missing host keeps the console request's tenant. The method does not
    /// read <c>__tenant</c>.
    /// </summary>
    protected virtual async Task<IActionResult> ReadAssetAsync(string? host, string file, Func<string, string, Task<CmsAssetDto?>> read)
    {
        if (!TrySplit(file, out var hash, out var extension))
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            return Asset(await read(hash, extension));
        }

        using var hold = await _hosts.OpenAssetAsync(host);
        if (hold.Reject)
        {
            return NotFound();
        }

        using var tenant = hold.Activate(_currentTenant);
        return Asset(await read(hash, extension));
    }

    protected virtual IActionResult Asset(CmsAssetDto? asset)
    {
        if (asset == null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = ImmutableCache;
        Response.Headers.ETag = "\"" + asset.Hash + "\"";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(Encoding.UTF8.GetBytes(asset.Content), asset.ContentType);
    }

    private static bool TrySplit(string file, out string hash, out string extension)
    {
        var dot = file.LastIndexOf('.');
        hash = dot > 0 ? file[..dot] : string.Empty;
        extension = dot > 0 ? file[(dot + 1)..] : string.Empty;
        return hash.Length > 0 && extension is "css" or "js";
    }
}
