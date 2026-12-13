using Shouldly;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Media;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.HttpApi.Tests;

/// <summary>Ops 2026-11-27 fonts. Public fonts stay on the tenant host. CORS never uses a star.</summary>
public class CmsPublicFontCorsTests
{
    [Fact]
    public void PublicFont_SameOriginOnPublicHost_Or_CorsAllowsOnlyThatTenantPublicHost()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var url = CmsPublicMediaUrl.Absolute(
            editorOrigin: "https://console.sufichain.com",
            publicRoot: "https://{0}.sufichain.com",
            tenantLabel: "acme",
            customDomain: null,
            fileId: id,
            fileName: "IranSans.woff2",
            baseDomain: "sufichain.com",
            scheme: "https");

        url.ShouldStartWith("https://acme.sufichain.com/cms/media/" + id.ToString("D"));
        url.ShouldNotContain("/api/file-manager");
        CmsPublicFontCors.Allows("https://acme.sufichain.com", new[] { "acme.sufichain.com" }, Array.Empty<string>())
            .ShouldBeTrue();
    }

    [Fact]
    public void PublicFont_OptionsPreflight_AllowsTenantPublicHost()
    {
        CmsPublicFontCors.Allows("https://shop.example", new[] { "shop.example" }, new[] { "*" }).ShouldBeTrue();
        CmsPublicFontCors.AllowCredentials.ShouldBeFalse();
    }

    [Fact]
    public void ForeignOrigin_IsRejected()
    {
        CmsPublicFontCors.Allows("https://evil.example", new[] { "acme.sufichain.com" }, new[] { "https://acme.sufichain.com" })
            .ShouldBeFalse();
    }

    [Fact]
    public void CorsStarWithCredentials_IsNotUsed()
    {
        CmsPublicFontCors.Allows("*", new[] { "acme.sufichain.com" }, new[] { "*" }).ShouldBeFalse();
        CmsPublicFontCors.Allows("https://evil.example", Array.Empty<string>(), new[] { "*" }).ShouldBeFalse();
        CmsPublicFontCors.AllowCredentials.ShouldBeFalse();
    }

    [Fact]
    public void CmsMedia_AllowsWoff2WoffTtfOtf()
    {
        CmsMediaStructureSeedContributor.Extensions.ShouldContain(".woff2");
        CmsMediaStructureSeedContributor.Extensions.ShouldContain(".woff");
        CmsMediaStructureSeedContributor.Extensions.ShouldContain(".ttf");
        CmsMediaStructureSeedContributor.Extensions.ShouldContain(".otf");
        CmsMediaStructureSeedContributor.MimeTypes.ShouldContain("font/woff2");
        CmsPublicFont.ContentType("IranSans.woff2", "application/octet-stream").ShouldBe("font/woff2");
        CmsPublicFont.ContentType("IranSans.woff", null).ShouldBe("font/woff");
        CmsPublicFont.ContentType("IranSans.ttf", null).ShouldBe("font/ttf");
        CmsPublicFont.ContentType("IranSans.otf", null).ShouldBe("font/otf");
    }

    [Fact]
    public void DefaultOrPrivateStructure_DoesNotGainFontOrAnonymousAccess()
    {
        var options = File.ReadAllText(Find("sufi-platform/modules/file-manager/src/SufiChain.SufiPlatform.FileManager.Application.Contracts/Configuration/FileManagerOptions.cs"));
        var method = options.Split("AddDefaultStructures()", 2)[1].Split("return this;", 2)[0];
        method.ShouldNotContain("woff");
        method.ShouldNotContain("font/");
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
