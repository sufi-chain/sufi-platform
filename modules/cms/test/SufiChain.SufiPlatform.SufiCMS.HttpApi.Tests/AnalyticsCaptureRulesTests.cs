using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Analytics;
using Volo.Abp.Validation;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class AnalyticsCaptureRulesTests
{
    [Fact]
    public void Prepare_trims_text_and_drops_an_empty_page_id()
    {
        var input = new CaptureAnalyticsEventDto
        {
            PageId = Guid.Empty,
            Route = "  /pricing  ",
            Type = AnalyticsEventType.Click,
            TrackKey = "  hero  ",
            Culture = " en ",
            Referrer = "  ",
            SessionKey = " session "
        };

        AnalyticsCaptureRules.Prepare(input);

        input.PageId.ShouldBeNull();
        input.Route.ShouldBe("/pricing");
        input.TrackKey.ShouldBe("hero");
        input.Culture.ShouldBe("en");
        input.Referrer.ShouldBeNull();
        input.SessionKey.ShouldBe("session");
    }

    [Fact]
    public void Prepare_rejects_a_blank_route()
    {
        var input = new CaptureAnalyticsEventDto { Route = "   ", Type = AnalyticsEventType.View };

        var error = Should.Throw<AbpValidationException>(() => AnalyticsCaptureRules.Prepare(input));

        error.ValidationErrors.ShouldContain(result => result.MemberNames.Contains(nameof(CaptureAnalyticsEventDto.Route)));
    }

    [Fact]
    public void Prepare_uses_the_localized_invalid_message()
    {
        var input = new CaptureAnalyticsEventDto { Route = "   ", Type = AnalyticsEventType.View };

        var error = Should.Throw<AbpValidationException>(() =>
            AnalyticsCaptureRules.Prepare(input, "required", "رویداد آمار نامعتبر است."));

        error.Message.ShouldBe("رویداد آمار نامعتبر است.");
    }

    [Fact]
    public void Prepare_uses_the_localized_required_message()
    {
        var error = Should.Throw<AbpValidationException>(() =>
            AnalyticsCaptureRules.Prepare(null!, "رویداد آمار لازم است.", "invalid"));

        error.Message.ShouldBe("رویداد آمار لازم است.");
    }

    [Fact]
    public void Prepare_accepts_null_optional_strings()
    {
        var input = new CaptureAnalyticsEventDto
        {
            Route = "/",
            Type = AnalyticsEventType.View
        };

        AnalyticsCaptureRules.Prepare(input);

        input.Culture.ShouldBeNull();
        input.Referrer.ShouldBeNull();
        input.SessionKey.ShouldBeNull();
        input.TrackKey.ShouldBeNull();
    }
}
