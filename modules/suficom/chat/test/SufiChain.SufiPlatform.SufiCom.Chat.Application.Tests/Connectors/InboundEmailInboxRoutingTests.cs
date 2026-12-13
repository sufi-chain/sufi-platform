using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Connectors;

public class InboundEmailInboxRoutingTests
{
    [Fact]
    public void Email_with_one_mailbox_stamps_channel_and_queue()
    {
        var binding = new ChannelAccountBinding
        {
            ChannelId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            QueueId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            IsEnabled = true
        };

        var chosen = InboundEmailInboxRouting.ChooseMailbox(new[] { binding });

        Assert.NotNull(chosen);
        Assert.Equal(binding.ChannelId, chosen!.ChannelId);
        Assert.Equal(binding.QueueId, chosen.QueueId);
    }

    [Fact]
    public void Email_without_a_single_mailbox_stays_unrouted()
    {
        Assert.Null(InboundEmailInboxRouting.ChooseMailbox(Array.Empty<ChannelAccountBinding>()));
        Assert.Null(InboundEmailInboxRouting.ChooseMailbox(new[]
        {
            new ChannelAccountBinding { ChannelId = Guid.NewGuid(), IsEnabled = true },
            new ChannelAccountBinding { ChannelId = Guid.NewGuid(), IsEnabled = true }
        }));
        Assert.True(InboundEmailInboxRouting.IncludeUnroutedEmail(ConversationKind.Email, null));
        Assert.False(InboundEmailInboxRouting.IncludeUnroutedEmail(ConversationKind.Support, null));
    }

    [Fact]
    public void Operator_inbox_includes_unrouted_email_and_a_notification()
    {
        var sessionId = Guid.Parse("1efb7e2e-8fa3-666f-daa3-3a252f01b4e6");
        var operatorId = Guid.Parse("43029140-0000-0000-0000-000000000001");
        var notification = InboundEmailInboxRouting.CreateNotification(
            sessionId,
            "QA mail",
            "pooria@example.com",
            new[] { operatorId });

        Assert.Equal(operatorId, Assert.Single(notification.UserIds));
        Assert.Contains(sessionId.ToString("D"), notification.Url, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("pooria@example.com", notification.Body);
        Assert.True(InboundEmailInboxRouting.IsInboxLockFailure(
            new InvalidOperationException("Could not obtain the distributed lock: AbpInbox_Default")));
        Assert.False(InboundEmailInboxRouting.IsInboxLockFailure(new InvalidOperationException("other")));
    }

    [Fact]
    public void Ingestor_and_operator_inbox_use_the_email_routing()
    {
        var ingestor = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Connectors/ChatInboundMessageIngestor.cs");
        Assert.Contains("FindSingleEnabledAsync", ingestor, StringComparison.Ordinal);
        Assert.Contains("PublishOperatorEmailNotificationAsync", ingestor, StringComparison.Ordinal);
        Assert.Contains("SufiCRM.ChannelSenderMatch", ingestor, StringComparison.Ordinal);
        Assert.Contains("AbpInbox_Default", ingestor, StringComparison.Ordinal);
        var inbox = Read("modules/suficom/chat/src/SufiChain.SufiPlatform.SufiCom.Chat.Application/Sessions/ChatSessionAppService.cs");
        Assert.Contains("ConversationKind.Email", inbox, StringComparison.Ordinal);
        Assert.Contains("session.ChannelId == null", inbox, StringComparison.Ordinal);
    }

    private static string Read(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !(Directory.Exists(Path.Combine(dir.FullName, "modules")) &&
                 File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.slnx"))))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, relative.Replace('/', Path.DirectorySeparatorChar)));
    }
}
