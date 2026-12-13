using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class NotifyVisitorTypingHubContractTests
{
    [Fact]
    public void Hub_exposes_NotifyVisitorTypingAsync_and_client_event()
    {
        var hubSource = File.ReadAllText(FindFile(
            "modules", "suficom", "chat", "src",
            "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi", "Realtime", "ChatHub.cs"));
        Assert.Contains("NotifyVisitorTypingAsync", hubSource, StringComparison.Ordinal);
        Assert.Contains("VisitorTypingChanged", hubSource, StringComparison.Ordinal);
        Assert.Contains("CanJoinSessionAsync(sessionId, anonymousVisitorId)", hubSource, StringComparison.Ordinal);

        Assert.Equal("VisitorTypingChanged", ChatRealtimeClientEvents.VisitorTypingChanged);
    }

    private static string FindFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }
}
