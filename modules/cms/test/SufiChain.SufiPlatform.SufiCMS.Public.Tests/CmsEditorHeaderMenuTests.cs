using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsEditorHeaderMenuTests
{
    private const string ProductionHeader = """
        <header class="cms-header">
          <div class="cms-container cms-header__inner">
            <cms-block name="site.brand"></cms-block>
            <nav class="cms-nav cms-nav--inline" aria-label="ناوبری اصلی">
              <cms-block name="menu" label="ناوبری اصلی"></cms-block>
            </nav>
            <div class="cms-header__tools">
              <details class="cms-nav-toggle">
                <summary class="cms-nav-toggle__button" aria-label="باز کردن منو">
                  <svg class="cms-nav-toggle__icon" viewBox="0 0 24 24"></svg>
                </summary>
                <nav class="cms-nav" aria-label="ناوبری اصلی">
                  <nav class="cms-menu" aria-label="ناوبری اصلی">
                    <ul>
                      <li><a href="/fa">خانه</a></li>
                      <li><a href="/fa">راه‌حل‌ها</a>
                        <ul><li><a href="/fa/p/foundation">متن‌باز</a></li></ul>
                      </li>
                      <li><a href="/fa/blog">بلاگ</a></li>
                    </ul>
                  </nav>
                </nav>
              </details>
              <nav class="cms-language-switcher" aria-label="زبان‌ها">
                <ul><li><span lang="fa">فارسی</span></li><li><a href="/en" lang="en">English</a></li></ul>
              </nav>
              <cms-block name="account.login"></cms-block>
            </div>
          </div>
        </header>
        """;

    [Fact]
    public void Editor_preview_shows_the_menu_once_with_the_public_classes()
    {
        const string header = """
            <header class="cms-header">
              <cms-block name="site.brand"></cms-block>
              <details class="cms-nav-toggle">
                <summary aria-label="باز کردن منو">منو</summary>
                <nav class="cms-nav" aria-label="ناوبری اصلی">
                  <cms-block name="menu"></cms-block>
                </nav>
              </details>
              <cms-block name="language.switcher"></cms-block>
              <cms-block name="account.login"></cms-block>
            </header>
            """;

        var editor = CmsPublicChrome.PrepareHeaderHtml(header, adminPreview: true);

        editor.ShouldBe(CmsPublicChrome.PrepareHeaderHtml(header, adminPreview: false));
        Count(editor, "name=\"menu\"").ShouldBe(1);
        Count(editor, "class=\"cms-nav\"").ShouldBe(1);
        Count(editor, "cms-nav-toggle").ShouldBe(1);
        editor.IndexOf("</details>", StringComparison.Ordinal).ShouldBeLessThan(editor.IndexOf("class=\"cms-nav\"", StringComparison.Ordinal));
        editor.ShouldContain("name=\"site.brand\"");
        editor.ShouldContain("language.switcher");
        editor.ShouldContain("account.login");
        editor.ShouldContain("باز کردن منو");
        CmsPublicChrome.PrepareHeaderHtml(editor, adminPreview: true).ShouldBe(editor);
    }

    [Fact]
    public void Editor_preview_keeps_one_desktop_nav_and_one_mobile_sibling()
    {
        var editor = CmsPublicChrome.PrepareHeaderHtml(ProductionHeader, adminPreview: true);
        var detailsEnd = editor.IndexOf("</details>", StringComparison.Ordinal);
        var mobileNav = editor.IndexOf("<nav class=\"cms-nav\"", detailsEnd, StringComparison.Ordinal);

        editor.ShouldBe(CmsPublicChrome.PrepareHeaderHtml(ProductionHeader, adminPreview: false));
        Count(editor, "cms-nav--inline").ShouldBe(1);
        Count(editor, "name=\"menu\"").ShouldBe(1);
        Count(editor, "class=\"cms-nav-toggle\"").ShouldBe(1);
        Count(editor, ">خانه<").ShouldBe(1);
        Count(editor, "راه‌حل‌ها").ShouldBe(1);
        Count(editor, "متن‌باز").ShouldBe(1);
        Count(editor, ">بلاگ<").ShouldBe(1);
        mobileNav.ShouldBeGreaterThan(detailsEnd);
        editor.ShouldContain("name=\"site.brand\"");
        editor.ShouldContain("cms-language-switcher");
        editor.ShouldContain("name=\"account.login\"");
        CmsPublicChrome.PrepareHeaderHtml(editor, adminPreview: true).ShouldBe(editor);
    }

    [Fact]
    public void Editor_preview_head_loads_the_published_menu_stylesheet_and_script()
    {
        var head = CmsPublicChrome.PreviewHeadMarkup(adminPreview: true, publishedHash: "abc123");

        Count(head, "data-cms-nav-css").ShouldBe(1);
        head.ShouldContain(CmsPublicChrome.NavStylesheetPath);
        Count(head, "data-cms-published-site-css").ShouldBe(1);
        head.ShouldContain(CmsUrls.SiteAsset("abc123", "css"));
        Count(head, "data-cms-nav-js").ShouldBe(1);
        head.ShouldContain(CmsPublicChrome.NavScriptPath);
        head.IndexOf("data-cms-nav-css", StringComparison.Ordinal)
            .ShouldBeLessThan(head.IndexOf("data-cms-published-site-css", StringComparison.Ordinal));

        var unpublished = CmsPublicChrome.PreviewHeadMarkup(adminPreview: true, publishedHash: "  ");
        unpublished.ShouldContain("data-cms-nav-css");
        unpublished.ShouldContain("data-cms-nav-js");
        unpublished.ShouldNotContain("data-cms-published-site-css");

        CmsPublicChrome.PreviewHeadMarkup(adminPreview: false, publishedHash: "abc123").ShouldBe(string.Empty);
    }

    [Fact]
    public void Empty_header_stays_empty()
    {
        CmsPublicChrome.PrepareHeaderHtml(null, adminPreview: true).ShouldBe(string.Empty);
        CmsPublicChrome.PrepareHeaderHtml(string.Empty, adminPreview: false).ShouldBe(string.Empty);
        CmsPublicChrome.PreviewHeadMarkup(adminPreview: true, publishedHash: null).ShouldContain(CmsPublicChrome.NavScriptPath);
    }

    private static int Count(string source, string token)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }
}
