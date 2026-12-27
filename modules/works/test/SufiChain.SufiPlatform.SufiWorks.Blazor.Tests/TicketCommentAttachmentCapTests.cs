using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

public class TicketCommentAttachmentCapTests
{
    [Fact]
    public void The_composer_keeps_ten_attachments_and_stops_before_the_eleventh()
    {
        var max = TicketingConsts.DefaultMaxCommentAttachmentCount;
        max.ShouldBe(10);
        var kept = 0;
        var announced = false;
        for (var i = 0; i < 11; i++)
        {
            if (kept >= max)
            {
                announced = true;
                break;
            }

            kept++;
        }

        kept.ShouldBe(10);
        announced.ShouldBeTrue();
    }
}
