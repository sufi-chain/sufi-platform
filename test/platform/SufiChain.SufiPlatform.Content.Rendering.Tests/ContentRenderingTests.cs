using Shouldly;
using SufiChain.SufiPlatform.Content.Rendering;
using Xunit;

namespace SufiChain.SufiPlatform.Content.Rendering.Tests;

public class ContentRenderingTests
{
    private readonly MarkdigMarkdownRenderer _renderer = new();
    private readonly HtmlSanitizerService _sanitizer = new();

    [Fact]
    public void Markdown_callouts_render_as_html_even_when_raw_html_is_disabled()
    {
        var html = _renderer.ToHtml(":::tip\nKeep the **cache** warm.\n:::");

        html.ShouldContain("sb-callout sb-callout--tip");
        html.ShouldContain("data-sb-callout=\"tip\"");
        html.ShouldContain("<strong>cache</strong>");
        html.ShouldNotContain("&lt;div");
    }

    [Fact]
    public void Markdown_escapes_raw_html_unless_the_option_allows_it()
    {
        _renderer.ToHtml("<script>alert(1)</script>").ShouldNotContain("<script>");
        _renderer.ToHtml("<em>kept</em>", new MarkdownRenderOptions { AllowRawHtml = true }).ShouldContain("<em>kept</em>");
    }

    [Fact]
    public void Public_policy_strips_script_and_javascript_urls()
    {
        var clean = _sanitizer.Sanitize(
            "<p onclick=\"alert(1)\">Hi</p><script>alert(1)</script><a href=\"javascript:alert(1)\">x</a>",
            HtmlSanitizerPolicies.KnowledgeBasePublic);

        clean.ShouldContain("<p>Hi</p>");
        clean.ShouldNotContain("script");
        clean.ShouldNotContain("onclick");
        clean.ShouldNotContain("javascript:");
    }

    [Fact]
    public void Cms_page_policy_keeps_https_iframes_and_drops_http_sources()
    {
        var https = _sanitizer.Sanitize(
            "<iframe src=\"https://www.youtube.com/embed/abc\"></iframe>",
            HtmlSanitizerPolicies.CmsPage);
        var http = _sanitizer.Sanitize(
            "<iframe src=\"http://example.com/embed\"></iframe>",
            HtmlSanitizerPolicies.CmsPage);

        https.ShouldContain("https://www.youtube.com/embed/abc");
        https.ShouldContain("sandbox=");
        http.ShouldNotContain("http://example.com/embed");
    }

    [Fact]
    public void Email_policy_removes_svg()
    {
        var clean = _sanitizer.Sanitize("<svg><circle cx=\"1\" cy=\"1\" r=\"1\"></circle></svg><p>Hi</p>", HtmlSanitizerPolicies.Email);

        clean.ShouldContain("<p>Hi</p>");
        clean.ShouldNotContain("<svg");
    }

    [Fact]
    public void Public_policy_keeps_callout_markup()
    {
        var html = _renderer.ToHtml(":::warn\nCheck the valve.\n:::");
        var clean = _sanitizer.Sanitize(html, HtmlSanitizerPolicies.KnowledgeBasePublic);

        clean.ShouldContain("<div");
        clean.ShouldContain("data-sb-callout=\"warn\"");
        clean.ShouldContain("Check the valve.");
        clean.ShouldNotContain("&lt;div");
    }
}
