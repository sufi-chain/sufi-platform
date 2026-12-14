using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class NotificationAudienceGapsTests
{
    [Fact]
    public void Count_reports_missing_addresses_for_the_checked_channels()
    {
        var recipients = new[]
        {
            new NotificationRecipientInput { Email = "a@example.com", PhoneNumber = "09120000000", UserId = Guid.NewGuid(), TelegramUserId = "1" },
            new NotificationRecipientInput { DisplayName = "No address yet" },
            new NotificationRecipientInput { Email = "b@example.com" }
        };

        var gaps = NotificationAudienceGaps.Count(recipients, email: true, phone: true, inApp: true, telegram: true);

        gaps.Total.ShouldBe(2);
        gaps.MissingEmail.ShouldBe(0);
        gaps.MissingPhone.ShouldBe(1);
        gaps.MissingUser.ShouldBe(1);
        gaps.MissingTelegram.ShouldBe(1);
    }
}
