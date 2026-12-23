using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsDomainInvariantTests
{
    [Fact]
    public void Robots_body_over_the_limit_throws_a_localized_error()
    {
        var robots = new RobotsTxt(Guid.NewGuid(), "User-agent: *\nAllow: /\n");
        var body = new string('a', CMSConsts.MaxRobotsBodyLength + 1);

        var error = Should.Throw<BusinessException>(() => robots.SetBody(body));

        error.Code.ShouldBe(CMSErrorCodes.RobotsTxtTooLarge);
        error.Data["max"].ShouldBe(CMSConsts.MaxRobotsBodyLength);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_outside_one_to_five_throws_a_localized_error(int value)
    {
        var error = Should.Throw<BusinessException>(() =>
            new Rating(Guid.NewGuid(), Guid.NewGuid(), value));

        error.Code.ShouldBe(CMSErrorCodes.InvalidRating);
        error.Data["Value"].ShouldBe(value);
    }

    [Fact]
    public void Page_cannot_use_itself_as_a_template()
    {
        var page = new Page(Guid.NewGuid(), PageKind.Page, "about", "en");

        var error = Should.Throw<BusinessException>(() => page.SetTemplate(page.Id));

        error.Code.ShouldBe(CMSErrorCodes.PageCannotUseItselfAsTemplate);
    }

    [Fact]
    public void Immediate_publish_rejects_an_expiry_that_is_not_after_now()
    {
        var now = new DateTime(2026, 9, 23, 12, 0, 0, DateTimeKind.Utc);
        var error = Should.Throw<BusinessException>(() => Page.EnsureExpiryAfter(now, now));
        error.Code.ShouldBe(CMSErrorCodes.InvalidScheduleWindow);

        var page = new Page(Guid.NewGuid(), PageKind.Page, "about", "en");
        page.AddVariant(Guid.NewGuid(), "en", "About");
        page.Publish(now, _ => "hash");
        var expiryError = Should.Throw<BusinessException>(() => page.SetExpiry(now));
        expiryError.Code.ShouldBe(CMSErrorCodes.InvalidScheduleWindow);
        page.SetExpiry(now.AddHours(1));
        page.ExpiresAt.ShouldBe(now.AddHours(1));
    }
}
