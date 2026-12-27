using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class LiveChatVisitorParticipantPlanTests
{
    [Fact]
    public void Anonymous_start_stores_only_the_browser_token()
    {
        var rows = LiveChatVisitorParticipantPlan.Create(false, null, "visitor-token");

        var row = Assert.Single(rows);
        Assert.Null(row.UserId);
        Assert.Equal("visitor-token", row.AnonymousVisitorId);
    }

    [Fact]
    public void Signed_in_start_keeps_a_user_row_and_a_browser_token_row()
    {
        var userId = Guid.NewGuid();
        var rows = LiveChatVisitorParticipantPlan.Create(true, userId, " visitor-token ");

        Assert.Equal(2, rows.Count);
        Assert.Equal(userId, rows[0].UserId);
        Assert.Null(rows[0].AnonymousVisitorId);
        Assert.Null(rows[1].UserId);
        Assert.Equal("visitor-token", rows[1].AnonymousVisitorId);
        Assert.DoesNotContain(rows, row => row.UserId.HasValue && !string.IsNullOrWhiteSpace(row.AnonymousVisitorId));
    }
}
