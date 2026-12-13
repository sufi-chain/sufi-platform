using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicNotFoundTests
{
    [Fact]
    public void Unpublished_or_missing_slug_is_flushed_only_after_the_not_found_path_is_marked()
    {
        CmsPublicNotFound.EndpointDiscardsBufferedBody(statusCode: 404, notFoundPath: null, isReExecuted: false)
            .ShouldBeTrue();
        CmsPublicNotFound.AssignsHttpStatusDuringRender(404).ShouldBeFalse();

        var path = CmsPublicNotFound.MarkHandled(null);
        path.ShouldBe(CmsPublicNotFound.HandledPath);
        CmsPublicNotFound.EndpointDiscardsBufferedBody(statusCode: 404, notFoundPath: path, isReExecuted: false)
            .ShouldBeFalse();
    }

    [Fact]
    public void MarkHandled_keeps_a_router_supplied_not_found_page()
    {
        CmsPublicNotFound.MarkHandled("/custom-missing").ShouldBe("/custom-missing");
    }

    [Fact]
    public void Draft_preview_stays_a_normal_rendered_response()
    {
        var preview = new CmsRoute(CmsRouteKind.Preview, null, "11111111-1111-1111-1111-111111111111");
        var share = new CmsRoute(CmsRouteKind.Share, null, "token");
        preview.IsDraft.ShouldBeTrue();
        share.IsDraft.ShouldBeTrue();

        CmsPublicNotFound.AssignsHttpStatusDuringRender(200).ShouldBeTrue();
        CmsPublicNotFound.EndpointDiscardsBufferedBody(statusCode: 200, notFoundPath: null, isReExecuted: false)
            .ShouldBeFalse();
    }

    [Theory]
    [InlineData(200)]
    [InlineData(403)]
    [InlineData(500)]
    public void Other_status_codes_are_still_assigned_during_render(int statusCode)
    {
        CmsPublicNotFound.AssignsHttpStatusDuringRender(statusCode).ShouldBeTrue();
        CmsPublicNotFound.EndpointDiscardsBufferedBody(statusCode, notFoundPath: null, isReExecuted: false)
            .ShouldBeFalse();
    }

    [Theory]
    [InlineData("en", "Page not found", "The page you are looking for does not exist or has moved.", "Back to the home page")]
    [InlineData("fa", "صفحه پیدا نشد", "صفحه‌ای که به دنبال آن هستید وجود ندارد یا منتقل شده است.", "بازگشت به صفحه اصلی")]
    public void Not_found_copy_is_localized(string culture, string title, string message, string backHome)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(FindLocalization(culture)));
        var texts = document.RootElement.GetProperty("texts");
        texts.GetProperty("Public:NotFound:Title").GetString().ShouldBe(title);
        texts.GetProperty("Public:NotFound:Message").GetString().ShouldBe(message);
        texts.GetProperty("Public:BackToHome").GetString().ShouldBe(backHome);
    }

    private static string FindLocalization(string culture)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "src",
                "SufiChain.SufiPlatform.SufiCMS.Domain.Shared",
                "Localization",
                "Cms",
                culture + ".json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"CMS {culture} localization was not found from {AppContext.BaseDirectory}.");
    }
}
