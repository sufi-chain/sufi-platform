using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsRouteCultureTests
{
    private static readonly string[] Enabled = { "fa", "en", "ar", "es" };

    [Theory]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData("ar", "ar")]
    [InlineData("es", "es")]
    public void Prefixed_Enabled_Culture_Is_Served(string prefix, string expected)
    {
        CmsRouteCulture.ResolvePrefixed(prefix, Enabled, "fa").ShouldBe(expected);
    }

    [Fact]
    public void Prefixed_Default_Culture_Is_Served_Not_404()
    {
        CmsRouteCulture.ResolvePrefixed("en", Enabled, "en").ShouldBe("en");
        CmsRouteCulture.ResolvePrefixed("fa", Enabled, "fa").ShouldBe("fa");
    }

    [Theory]
    [InlineData("de")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_Or_Empty_Prefix_Is_Not_Served(string? prefix)
    {
        CmsRouteCulture.ResolvePrefixed(prefix, Enabled, "fa").ShouldBeNull();
    }
}