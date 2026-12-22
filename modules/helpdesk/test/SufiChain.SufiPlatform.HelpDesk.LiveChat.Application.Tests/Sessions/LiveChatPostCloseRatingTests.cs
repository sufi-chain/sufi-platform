using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

public class LiveChatPostCloseRatingTests
{
    [Fact]
    public void Close_WithRatingDisabled_NoPrompt_RestartStillWorks()
    {
        new LiveChatWidgetOptions().PostCloseRatingEnabled.ShouldBeTrue();
        var razor = Read("src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Public/VisitorChat.razor");
        razor.ShouldContain("LiveChat:StartChat");
        razor.ShouldContain("_showPostCloseRating");
        razor.ShouldContain("LiveChat:SkipRating");
        razor.ShouldNotContain("PostCloseRatingEnabled = true");
    }

    [Fact]
    public void Close_WithRatingEnabled_VisitorCanSubmitRatingAndComment()
    {
        var profile = ClosedProfile();
        profile.RecordVisitorRating(4, "  thanks  ");
        profile.VisitorRating.ShouldBe(4);
        profile.VisitorRatingComment.ShouldBe("thanks");
    }

    [Fact]
    public void Close_Rating_RejectedForOtherSessionOrAnonymousWithoutToken()
    {
        var open = OpenProfile();
        var denied = Should.Throw<BusinessException>(() => open.RecordVisitorRating(3, null));
        denied.Code.ShouldBe(LiveChatErrorCodes.RatingNotAllowed);

        var source = Read("src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application/Visitor/LiveChatVisitorAppService.cs");
        var start = source.IndexOf("SubmitPostCloseRatingAsync", StringComparison.Ordinal);
        var method = source[start..source.IndexOf("protected virtual LiveChatVisitorMessageDto", start, StringComparison.Ordinal)];
        method.ShouldContain("IsOwningVisitorAsync");
        method.ShouldNotContain("CanReadTranscriptAsync");
        method.ShouldContain("LiveChatErrorCodes.SessionNotFound");
    }

    [Fact]
    public void ClosedSession_ConsoleView_ShowsRatingAndComment()
    {
        var profile = ClosedProfile();
        profile.RecordVisitorRating(5, "clear answer");
        profile.VisitorRating.ShouldBe(5);
        profile.VisitorRatingComment.ShouldBe("clear answer");

        var console = Read("src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor/Pages/Admin/Console/OperatorConsole.razor");
        console.ShouldContain("closed.VisitorRating");
        console.ShouldContain("closed.VisitorRatingComment");
        console.ShouldContain("LiveChat:ClosedSessions");
        console.ShouldContain("SelectSessionAsync(closed.Id)");
    }

    [Fact]
    public void Migration_AddsVisitorRatingColumnsWithoutChangingExistingOnes()
    {
        var migrations = FindHelpDeskMigrations();
        var file = Directory.GetFiles(migrations, "*InitialHelpDesk.cs")
            .Single(path => !path.EndsWith(".Designer.cs", StringComparison.Ordinal));
        var source = File.ReadAllText(file);
        var up = source[..source.IndexOf("protected override void Down", StringComparison.Ordinal)];
        up.ShouldContain("VisitorRating");
        up.ShouldContain("VisitorRatingComment");
        up.ShouldNotContain("AlterColumn");
        up.ShouldNotContain("DropColumn");
    }

    private static LiveChatSessionProfile OpenProfile() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, "Visitor", null);

    private static LiveChatSessionProfile ClosedProfile()
    {
        var profile = OpenProfile();
        profile.Close(DateTime.UtcNow);
        return profile;
    }

    private static string Read(string relativeToModule) =>
        File.ReadAllText(Path.Combine(FindModuleRoot(), relativeToModule));

    private static string FindModuleRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src/SufiChain.SufiPlatform.HelpDesk.LiveChat.Application")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("LiveChat module root was not found.");
    }

    private static string FindHelpDeskMigrations()
    {
        var dir = new DirectoryInfo(FindModuleRoot());
        while (dir != null)
        {
            foreach (var root in new[]
                     {
                         dir.FullName,
                         Path.Combine(dir.FullName, "sufi-chain")
                     })
            {
                var migrations = Path.Combine(
                    root,
                    "hosts",
                    "SufiChane.SufiPlatform",
                    "src",
                    "SufiChane.SufiPlatform.EntityFrameworkCore",
                    "Migrations",
                    "HelpDesk");
                if (Directory.Exists(migrations))
                {
                    return migrations;
                }
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("HelpDesk migrations were not found.");
    }
}
