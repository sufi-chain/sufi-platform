using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public class KbPublicReadingTests
{
    private const string Article = """
        # HelpDesk Knowledge Base

        The public portal is /kb.

        ## 2. Concepts

        Published articles.

        ## 15. AI Knowledge Section

        ### Feature Summary

        Readers should not see this. Raw console path: /panel/helpdesk/kb/articles

        ## 16. Kept

        Still visible.
        """;

    [Fact]
    public void Index_keeps_the_ai_context_section()
    {
        var indexed = KbPublicArticleText.ForIndex(Article);

        indexed.ShouldBe(Article);
        indexed.ShouldContain("AI Knowledge Section");
        indexed.ShouldContain("/panel/helpdesk/kb/articles");
    }

    [Fact]
    public void Readers_hide_the_ai_context_section_and_the_repeated_title()
    {
        var reader = KbPublicArticleText.ForReaders(Article);

        reader.ShouldNotContain("AI Knowledge Section");
        reader.ShouldNotContain("Feature Summary");
        reader.ShouldNotContain("/panel/helpdesk/kb/articles");
        reader.ShouldContain("## 16. Kept");
        reader.ShouldContain("The public portal is /kb.");
        reader.ShouldNotContain("# HelpDesk Knowledge Base");
    }

    [Theory]
    [InlineData("## ۱۵. بخش دانش هوش مصنوعی")]
    [InlineData("## 15. Sección de conocimiento de IA")]
    [InlineData("## قسم معرفة الذكاء الاصطناعي")]
    [InlineData("## AI context")]
    public void Readers_hide_localized_ai_context_headings(string heading)
    {
        var markdown = "# Title\n\nVisible.\n\n" + heading + "\n\nSecret for the model.\n";

        KbPublicArticleText.ForReaders(markdown).ShouldNotContain("Secret for the model.");
        KbPublicArticleText.ForReaders(markdown, hideAiContextSection: false).ShouldContain("Secret for the model.");
    }

    [Fact]
    public void Reader_html_has_one_heading_level_for_the_title_and_ids_for_the_toc()
    {
        var converter = new KBArticleContentConverter();
        var html = converter.RenderForReaders(Article);
        var headings = converter.GetReaderHeadings(Article);

        html.ShouldNotContain("<h1");
        html.ShouldNotContain("Feature Summary");
        html.ShouldContain("id=\"2-concepts\"");
        html.ShouldContain("Kept");
        headings.ShouldContain(heading => heading.Id == "2-concepts" && heading.Level == 2);
        headings.ShouldNotContain(heading => heading.Text.Contains("AI Knowledge", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Stored_html_is_rendered_and_script_is_removed()
    {
        var converter = new KBArticleContentConverter();
        var html = converter.RenderForReaders("<p>مقاله مرتبط <strong>پشتیبانی</strong></p><script>alert(1)</script><img src=x onerror=alert(1)>");

        html.ShouldContain("<p>");
        html.ShouldContain("پشتیبانی");
        html.ShouldNotContain("<script");
        html.ShouldNotContain("onerror");
        html.ShouldNotContain("&lt;p&gt;");
    }

    [Fact]
    public void Search_snippet_highlights_text_and_keeps_only_mark()
    {
        var rendered = new KBArticleContentConverter().RenderForReaders("<p>مقاله مرتبط پشتیبانی</p><script>bad()</script>");
        var snippet = KbPublicHtml.Snippet(rendered, "پشتیبانی");

        snippet.ShouldContain("<mark>پشتیبانی</mark>");
        snippet.ShouldContain("<p>");
        snippet.ShouldNotContain("<script");
        snippet.ShouldNotContain("&lt;p&gt;");
        KbPublicHtml.Highlight("<p>safe</p>", "<script>").ShouldNotContain("<script>");
    }

    [Fact]
    public void Turning_the_option_off_keeps_the_ai_context_section_for_readers()
    {
        var converter = new KBArticleContentConverter { HideAiContextSection = false };

        converter.RenderForReaders(Article).ShouldContain("Feature Summary");
    }

    [Fact]
    public void Dates_and_digits_follow_the_article_language()
    {
        var updated = new DateTime(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        var persianYear = new System.Globalization.PersianCalendar().GetYear(updated).ToString();
        KbPublicArticleText.FormatDate(updated, "en").ShouldBe("2026-10-27");
        KbPublicArticleText.FormatDate(updated, "fa").ShouldNotContain("2026");
        KbPublicArticleText.FormatDate(updated, "fa").ShouldStartWith(KbPublicArticleText.LocalizeDigits(persianYear, "fa"));
        KbPublicArticleText.FormatNumber(12, "en").ShouldBe("12");
        KbPublicArticleText.FormatNumber(12, "fa").ShouldBe("۱۲");
        KbPublicArticleText.FormatNumber(12, "ar").ShouldBe("١٢");
    }

    [Theory]
    [InlineData("/kb/guide/en/articles/tickets", "en", false)]
    [InlineData("/kb/guide/fa", "fa", true)]
    [InlineData("https://console.sufichain.com/kb/guide/ar/search?q=1", "ar", true)]
    public void Document_culture_comes_from_the_url_language(string path, string language, bool rtl)
    {
        KbPublicPath.TryGetDocumentCulture(path, out var culture).ShouldBeTrue();
        culture.Name.ShouldBe(language);
        culture.IsRightToLeft.ShouldBe(rtl);
    }

    [Theory]
    [InlineData("/kb")]
    [InlineData("/kb/guide")]
    [InlineData("/panel")]
    [InlineData("/kbase")]
    public void Paths_without_a_language_segment_do_not_set_a_document_culture(string path)
    {
        KbPublicPath.TryGetDocumentCulture(path, out _).ShouldBeFalse();
    }

    [Fact]
    public void Knowledge_base_zone_does_not_match_a_longer_prefix()
    {
        KbPublicPath.IsKnowledgeBase("/kb").ShouldBeTrue();
        KbPublicPath.IsKnowledgeBase("/kb/guide/en").ShouldBeTrue();
        KbPublicPath.IsKnowledgeBase("/kbase").ShouldBeFalse();
        KbPublicPath.IsKnowledgeBase("/panel").ShouldBeFalse();
    }

    [Fact]
    public void WithLanguage_keeps_article_category_and_search_paths()
    {
        KbPublicPath.WithLanguage("/kb/guide/fa/articles/tickets", "en", "guide")
            .ShouldBe("/kb/guide/en/articles/tickets");
        KbPublicPath.WithLanguage("/kb/guide/en/categories/helpdesk", "fa", "guide")
            .ShouldBe("/kb/guide/fa/categories/helpdesk");
        KbPublicPath.WithLanguage("https://public.example/kb/guide/fa/search?q=ticket", "en", "guide")
            .ShouldBe("/kb/guide/en/search?q=ticket");
        KbPublicPath.WithLanguage("/panel", "en", "guide")
            .ShouldBe("/kb/guide/en");
    }

    [Fact]
    public void Entering_the_knowledge_base_or_changing_language_reloads_the_document()
    {
        KbPublicNavigation.RequiresDocumentReload("/panel", "/kb/guide/en").ShouldBeTrue();
        KbPublicNavigation.RequiresDocumentReload("/kb/guide/fa/articles/a", "/kb/guide/en/articles/a").ShouldBeTrue();
        KbPublicNavigation.RequiresDocumentReload("/kb/guide/en/articles/a", "/kb/guide/en/articles/b").ShouldBeFalse();
        KbPublicNavigation.RequiresDocumentReload("/kb/guide/en", "/panel").ShouldBeTrue();
        KbPublicNavigation.RequiresDocumentReload("/", "/p/about").ShouldBeFalse();
    }
}
