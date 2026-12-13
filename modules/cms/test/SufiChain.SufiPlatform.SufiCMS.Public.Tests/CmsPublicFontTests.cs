using System.Text.Json;
using Bunit;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>I18N-14. Public pages ship Vazirmatn and the seed stack puts it first.</summary>
public class CmsPublicFontTests : BunitContext
{
    [Fact]
    public void SeedDesignTokens_FaFontStack_StartsWithVazirmatn()
    {
        using var document = JsonDocument.Parse(CmsSeedResources.Read(CmsSeedResources.DesignTokens));
        var body = document.RootElement.GetProperty("--cms-font-body").GetString();
        var heading = document.RootElement.GetProperty("--cms-font-heading").GetString();

        Assert.StartsWith("Vazirmatn,", body, StringComparison.Ordinal);
        Assert.StartsWith("Vazirmatn,", heading, StringComparison.Ordinal);
    }

    [Fact]
    public void PublicLayout_Fa_LinksFontCssAndPreload()
    {
        var cut = Render<CmsPublicFontLinks>(parameters => parameters.Add(component => component.Culture, "fa"));

        Assert.Contains(CmsPublicFontLinks.StylesheetPath, cut.Markup, StringComparison.Ordinal);
        Assert.Contains("rel=\"preload\"", cut.Markup, StringComparison.Ordinal);
        Assert.Contains(CmsPublicFontLinks.RegularFontPath, cut.Markup, StringComparison.Ordinal);
        Assert.Contains("as=\"font\"", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void PublicLayout_Ar_LinksFontPreload()
    {
        var cut = Render<CmsPublicFontLinks>(parameters => parameters.Add(component => component.Culture, "ar-SA"));

        Assert.Contains("rel=\"preload\"", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void PublicLayout_En_NoFontPreload()
    {
        var cut = Render<CmsPublicFontLinks>(parameters => parameters.Add(component => component.Culture, "en"));

        Assert.Contains(CmsPublicFontLinks.StylesheetPath, cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("rel=\"preload\"", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void VazirmatnWoff2_IsEmbedded()
    {
        var assembly = typeof(CmsPublicFontLinks).Assembly;
        AssertWoff2(assembly, "SufiCMS.PublicFonts.vazirmatn-arabic-400.woff2");
        AssertWoff2(assembly, "SufiCMS.PublicFonts.vazirmatn-arabic-700.woff2");
    }

    private static void AssertWoff2(System.Reflection.Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name);
        Assert.NotNull(stream);
        var header = new byte[4];
        Assert.Equal(4, stream!.Read(header, 0, 4));
        Assert.Equal((byte)'w', header[0]);
        Assert.Equal((byte)'O', header[1]);
        Assert.Equal((byte)'F', header[2]);
        Assert.Equal((byte)'2', header[3]);
    }
}
