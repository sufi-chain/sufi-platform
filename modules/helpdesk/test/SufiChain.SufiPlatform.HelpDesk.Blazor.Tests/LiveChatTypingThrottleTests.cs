using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Typing;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class LiveChatTypingThrottleTests
{
    [Fact]
    public void Throttle_allows_first_typing_then_blocks_until_interval()
    {
        var start = DateTime.Parse("2026-11-21T12:00:00Z").ToUniversalTime();
        LiveChatTypingThrottle.ShouldSend(true, previouslySent: false, start, DateTime.MinValue, TimeSpan.FromSeconds(3))
            .ShouldBeTrue();
        LiveChatTypingThrottle.ShouldSend(true, previouslySent: true, start.AddSeconds(1), start, TimeSpan.FromSeconds(3))
            .ShouldBeFalse();
        LiveChatTypingThrottle.ShouldSend(true, previouslySent: true, start.AddSeconds(3), start, TimeSpan.FromSeconds(3))
            .ShouldBeTrue();
    }

    [Fact]
    public void Throttle_allows_stop_typing_only_after_a_prior_send()
    {
        var now = DateTime.UtcNow;
        LiveChatTypingThrottle.ShouldSend(false, previouslySent: false, now, DateTime.MinValue, TimeSpan.FromSeconds(3))
            .ShouldBeFalse();
        LiveChatTypingThrottle.ShouldSend(false, previouslySent: true, now, now, TimeSpan.FromSeconds(3))
            .ShouldBeTrue();
    }

    [Fact]
    public void VisitorTyping_exists_in_four_cultures()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(FindLiveChatJson(culture));
            json.ShouldContain("LiveChat:VisitorTyping");
            if (culture == "fa")
            {
                json.ShouldContain("مشتری در حال نوشتن است");
            }
        }
    }

    private static string FindLiveChatJson(string culture)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "modules",
                "helpdesk",
                "src",
                "SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain.Shared",
                "Localization",
                "LiveChat",
                $"{culture}.json");
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException($"LiveChat/{culture}.json");
    }
}
