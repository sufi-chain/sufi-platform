using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Media;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Caching;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicAssetHostTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid PageA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PageB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task Mapped_domains_serve_their_own_assets_and_an_unknown_domain_is_denied()
    {
        var ambient = new AmbientTenant();
        var reads = 0;
        var cms = Substitute.For<IPublicCmsAppService>();
        cms.GetSiteAssetAsync(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call =>
            {
                reads++;
                return Task.FromResult(Site(ambient.Id, call.ArgAt<string>(0), call.ArgAt<string>(1)));
            });
        cms.GetPageAssetAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(call =>
            {
                reads++;
                return Task.FromResult(Page(ambient.Id, call.ArgAt<Guid>(0), call.ArgAt<string>(1), call.ArgAt<string>(2)));
            });

        var controller = new CmsPublicFileController(cms, Substitute.For<IPublicCmsMediaAppService>(), Gate(ambient), ambient)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.HttpContext.Request.Headers["__tenant"] = TenantB.ToString();

        using (ambient.Change(TenantB))
        {
            await AssertFile(await controller.GetSiteAssetAsync("tenanta.css", "a.example.com"), "text/css", "body{color:a}");
            await AssertFile(await controller.GetSiteAssetAsync("tenanta.js", "a.example.com"), "text/javascript", "window.site=\"a\"");
            await AssertFile(await controller.GetPageAssetAsync(PageA, "pagea.css", "a.example.com"), "text/css", ".page{color:a}");
            await AssertFile(await controller.GetPageAssetAsync(PageA, "pagea.js", "a.example.com"), "text/javascript", "window.page=\"a\"");
            (await controller.GetSiteAssetAsync("tenantb.css", "a.example.com")).ShouldBeOfType<NotFoundResult>();
            (await controller.GetPageAssetAsync(PageB, "pageb.js", "a.example.com")).ShouldBeOfType<NotFoundResult>();
        }

        using (ambient.Change(TenantA))
        {
            await AssertFile(await controller.GetSiteAssetAsync("tenantb.css", "b.example.com"), "text/css", "body{color:b}");
            await AssertFile(await controller.GetSiteAssetAsync("tenantb.js", "b.example.com"), "text/javascript", "window.site=\"b\"");
            await AssertFile(await controller.GetPageAssetAsync(PageB, "pageb.css", "b.example.com"), "text/css", ".page{color:b}");
            await AssertFile(await controller.GetPageAssetAsync(PageB, "pageb.js", "b.example.com"), "text/javascript", "window.page=\"b\"");
            (await controller.GetSiteAssetAsync("tenanta.css", "b.example.com")).ShouldBeOfType<NotFoundResult>();
        }

        using (ambient.Change(TenantB))
        {
            await AssertFile(await controller.GetSiteAssetAsync("hostsite.css", "sufichain.com"), "text/css", "body{color:host}");
            var before = reads;
            (await controller.GetSiteAssetAsync("hostsite.css", "unknown.example.com")).ShouldBeOfType<NotFoundResult>();
            (await controller.GetPageAssetAsync(PageA, "pagea.css", "unknown.example.com")).ShouldBeOfType<NotFoundResult>();
            reads.ShouldBe(before);
        }
    }

    [Fact]
    public async Task Media_uses_the_domain_tenant_and_stays_anonymous()
    {
        var ambient = new AmbientTenant();
        var fileId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var reads = 0;
        var media = Substitute.For<IPublicCmsMediaAppService>();
        media.GetAsync(fileId).Returns(_ =>
        {
            reads++;
            if (ambient.Id != TenantA)
            {
                return Task.FromResult<CmsMediaContentDto?>(null);
            }

            return Task.FromResult<CmsMediaContentDto?>(new CmsMediaContentDto
            {
                FileId = fileId,
                FileName = "photo.webp",
                MimeType = "image/webp",
                Content = [1, 2, 3, 4]
            });
        });
        var controller = new CmsPublicFileController(Substitute.For<IPublicCmsAppService>(), media, Gate(ambient), ambient)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        using (ambient.Change(TenantB))
        {
            var file = (await controller.GetMediaAsync(fileId, "photo.webp", "a.example.com")).ShouldBeOfType<FileContentResult>();
            file.ContentType.ShouldBe("image/webp");
            file.FileContents.ShouldBe([1, 2, 3, 4]);
            (await controller.GetMediaAsync(fileId, null, "unknown.example.com")).ShouldBeOfType<NotFoundResult>();
            reads.ShouldBe(1);
        }

        using (ambient.Change(null))
        {
            var hostFile = (await controller.GetMediaAsync(fileId, null, null)).ShouldBeOfType<NotFoundResult>();
            hostFile.StatusCode.ShouldBe(404);
        }
    }

    [Fact]
    public async Task PublishedPage_CmsImage_LoadsAnonymously()
    {
        typeof(CmsPublicFileController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), inherit: true)
            .ShouldBeEmpty();
        typeof(PublicCmsMediaAppService).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), inherit: true)
            .ShouldNotBeEmpty();

        var fileId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        var media = Substitute.For<IPublicCmsMediaAppService>();
        media.GetAsync(fileId).Returns(new CmsMediaContentDto
        {
            FileId = fileId,
            FileName = "Hero Photo.PNG",
            MimeType = "image/png",
            Content = [9, 8, 7]
        });
        var ambient = new AmbientTenant();
        var controller = new CmsPublicFileController(
            Substitute.For<IPublicCmsAppService>(),
            media,
            Gate(ambient),
            ambient)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        CmsUrls.Media(fileId, "Hero Photo.PNG").ShouldContain(fileId.ToString());
        using (ambient.Change(TenantA))
        {
            var file = (await controller.GetMediaAsync(fileId, "Hero Photo.PNG", host: null)).ShouldBeOfType<FileContentResult>();
            file.ContentType.ShouldBe("image/png");
            file.FileContents.ShouldBe([9, 8, 7]);
        }
    }

    private static async Task AssertFile(IActionResult result, string media, string body)
    {
        var file = result.ShouldBeOfType<FileContentResult>();
        file.ContentType.ShouldStartWith(media);
        Encoding.UTF8.GetString(file.FileContents).ShouldBe(body);
        await Task.CompletedTask;
    }

    private static CmsAssetDto? Site(Guid? tenant, string hash, string extension)
    {
        var (owner, css, js) = hash switch
        {
            "tenanta" => (TenantA, "body{color:a}", "window.site=\"a\""),
            "tenantb" => (TenantB, "body{color:b}", "window.site=\"b\""),
            "hostsite" => ((Guid?)null, "body{color:host}", "window.site=\"host\""),
            _ => ((Guid?)Guid.Empty, "", "")
        };
        if (owner == Guid.Empty || owner != tenant)
        {
            return null;
        }

        return Asset(extension, css, js, hash);
    }

    private static CmsAssetDto? Page(Guid? tenant, Guid variantId, string hash, string extension)
    {
        if (tenant == TenantA && variantId == PageA && hash == "pagea")
        {
            return Asset(extension, ".page{color:a}", "window.page=\"a\"", hash);
        }

        if (tenant == TenantB && variantId == PageB && hash == "pageb")
        {
            return Asset(extension, ".page{color:b}", "window.page=\"b\"", hash);
        }

        return null;
    }

    private static CmsAssetDto? Asset(string extension, string css, string js, string hash)
    {
        var content = extension == "css" ? css : extension == "js" ? js : null;
        return content == null
            ? null
            : new CmsAssetDto
            {
                Content = content,
                ContentType = extension == "css" ? "text/css; charset=utf-8" : "text/javascript; charset=utf-8",
                Hash = hash
            };
    }

    private static CmsPublicHostGate Gate(AmbientTenant ambient)
    {
        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(CMSSettings.PublicHostTenantSites).Returns("true");
        var domains = Substitute.For<ITenantDomainStore>();
        domains.ListPublicHostsAsync().Returns(
        [
            new TenantPublicHost
            {
                TenantId = TenantA,
                Name = "acme",
                PrimarySubdomain = "acme",
                NormalizedName = "acme",
                CustomHosts = ["a.example.com"]
            },
            new TenantPublicHost
            {
                TenantId = TenantB,
                Name = "beta",
                PrimarySubdomain = "beta",
                NormalizedName = "beta",
                CustomHosts = ["b.example.com"]
            }
        ]);
        return new CmsPublicHostGate(
            ambient,
            settings,
            domains,
            Substitute.For<IDistributedCache<CmsPublicHostMapCacheItem>>(),
            Options.Create(new CmsPublicHostOptions { MapCacheSeconds = 0, BaseDomain = "sufichain.com" }));
    }

    private sealed class AmbientTenant : ICurrentTenant
    {
        private readonly AsyncLocal<Stack<Guid?>?> _stack = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _stack.Value is { Count: > 0 } stack ? stack.Peek() : null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null)
        {
            var stack = _stack.Value ??= new Stack<Guid?>();
            stack.Push(id);
            return new Pop(stack);
        }

        private sealed class Pop : IDisposable
        {
            private readonly Stack<Guid?> _stack;
            private bool _done;

            public Pop(Stack<Guid?> stack) => _stack = stack;

            public void Dispose()
            {
                if (_done || _stack.Count == 0)
                {
                    return;
                }

                _done = true;
                _stack.Pop();
            }
        }
    }
}
