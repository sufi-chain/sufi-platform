using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

/// <summary>#464 scope 6: inbox brand colours reach the chat frame only as validated hex values.</summary>
public class LiveChatBrandColorTests
{
    [Theory]
    [InlineData("#0067A5", "#0067a5")]
    [InlineData(" #fff ", "#fff")]
    [InlineData("#0067A5CC", "#0067a5cc")]
    public void Hex_colours_are_kept_lower_case(string input, string expected)
    {
        Assert.Equal(expected, LiveChatBrandColor.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12")]
    [InlineData("#0067A5; } body { display:none")]
    [InlineData("url(javascript:alert(1))")]
    [InlineData("var(--x)")]
    public void Anything_else_is_dropped(string? input)
    {
        Assert.Null(LiveChatBrandColor.Normalize(input));
    }

    [Fact]
    public void Css_variables_carry_brand_and_text_colour()
    {
        Assert.Equal(
            "--lc-brand: #0067a5; --lc-brand-text: #ffffff;",
            LiveChatBrandColor.BuildCssVariables("#0067A5", "#FFFFFF"));
    }

    [Fact]
    public void Invalid_text_colour_falls_back_to_white()
    {
        Assert.Equal(
            "--lc-brand: #112233; --lc-brand-text: #ffffff;",
            LiveChatBrandColor.BuildCssVariables("#112233", "white;}"));
    }

    [Fact]
    public void No_valid_brand_colour_means_no_override()
    {
        Assert.Null(LiveChatBrandColor.BuildCssVariables("expression(alert(1))", "#000"));
        Assert.Null(LiveChatBrandColor.BuildCssVariables(null, null));
    }

    [Fact]
    public void Default_widget_options_brand_the_frame_and_use_the_larger_panel()
    {
        var options = LiveChatWidgetOptions.CreateDefault();
        Assert.Equal("--lc-brand: #0067a5; --lc-brand-text: #ffffff;",
            LiveChatBrandColor.BuildCssVariables(options.PrimaryColor, options.TextColor));
        Assert.Equal(380, options.PanelWidthPx);
        Assert.Equal(580, options.PanelHeightPx);
    }

    [Theory]
    [InlineData("rgb(124, 58, 237)", "rgb(124, 58, 237)")]
    [InlineData("rgba(255, 255, 255, 0.06)", "rgba(255, 255, 255, 0.06)")]
    public void LiveChatBrandColor_Rgb_Accepted(string input, string expected)
    {
        Assert.Equal(expected, LiveChatBrandColor.Normalize(input));
    }

    [Theory]
    [InlineData("red;}body{display:none")]
    [InlineData("url(x)")]
    [InlineData("var(--x)")]
    [InlineData("expression(1)")]
    [InlineData("rgb(999, 0, 0)")]
    public void LiveChatBrandColor_Injection_Rejected(string input)
    {
        Assert.Null(LiveChatBrandColor.Normalize(input));
    }

    [Fact]
    public void BrandText_LowContrastGiven_UsesComputedWhite()
    {
        var text = LiveChatBrandColor.ContrastText("#7c3aed", "#050712");
        Assert.Equal("#ffffff", text);
        Assert.True(LiveChatBrandColor.MinimumTextContrast <= 4.5);
        var style = LiveChatBrandColor.BuildCssVariables("#7c3aed", "#050712");
        Assert.Contains("--lc-brand-text: #ffffff", style, StringComparison.Ordinal);
    }

    [Fact]
    public void EmbedPalette_OverridesInboxBrand()
    {
        var palette = new LiveChatEmbedPalette
        {
            Primary = "#7c3aed",
            Accent = "#22d3ee",
            Background = "#050712",
            Surface = "rgba(255, 255, 255, 0.06)"
        };

        var style = LiveChatBrandColor.BuildCssVariables(palette, "#0067A5", "#ffffff");

        Assert.Contains("--lc-brand: #7c3aed", style, StringComparison.Ordinal);
        Assert.Contains("--lc-bg: #050712", style, StringComparison.Ordinal);
        Assert.Contains("--lc-accent: #22d3ee", style, StringComparison.Ordinal);
        Assert.DoesNotContain("#0067a5", style, StringComparison.Ordinal);
    }
}
