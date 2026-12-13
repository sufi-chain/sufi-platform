using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.Mapping;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Connections;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Sessions;

public class ChatSessionChannelStampTests
{
    [Fact]
    public void AssignChannel_stamps_the_session_and_the_mapper_copies_it()
    {
        var channelId = Guid.NewGuid();
        var session = NewSession();

        session.ChannelId.ShouldBeNull();
        session.AssignChannel(channelId);
        session.ChannelId.ShouldBe(channelId);

        var mapper = new ChatApplicationMapper();
        mapper.ToDto(session).ChannelId.ShouldBe(channelId);
        mapper.ToListDto(session).ChannelId.ShouldBe(channelId);
    }

    [Fact]
    public void AssignChannel_rejects_an_empty_identifier()
    {
        var session = NewSession();

        var error = Should.Throw<Volo.Abp.BusinessException>(() => session.AssignChannel(Guid.Empty));
        error.Code.ShouldBe(ChatErrorCodes.ChannelNotFound);
        session.ChannelId.ShouldBeNull();
    }

    [Fact]
    public void AssignQueue_stamps_the_session_and_rejects_an_empty_identifier()
    {
        var queueId = Guid.NewGuid();
        var session = NewSession();
        session.AssignQueue(queueId);
        session.QueueId.ShouldBe(queueId);

        var mapper = new ChatApplicationMapper();
        mapper.ToDto(session).QueueId.ShouldBe(queueId);
        mapper.ToListDto(session).QueueId.ShouldBe(queueId);

        var error = Should.Throw<Volo.Abp.BusinessException>(() => session.AssignQueue(Guid.Empty));
        error.Code.ShouldBe(ChatErrorCodes.QueueNotFound);
        session.QueueId.ShouldBe(queueId);
    }

    [Fact]
    public void Transfer_moves_the_queue_and_keeps_the_original_connector()
    {
        var sales = Guid.NewGuid();
        var salesQueue = Guid.NewGuid();
        var support = Guid.NewGuid();
        var supportQueue = Guid.NewGuid();
        var connectionId = Guid.NewGuid();
        var session = NewSession();
        session.AssignChannel(sales);
        session.AssignQueue(salesQueue);
        session.SetConnectorMetadata(new ChannelSessionConnectorMetadata
        {
            ConnectorName = "Telegram",
            ExternalThreadId = "bot:42",
            ExternalParticipantAddress = "42",
            ConnectionId = connectionId
        });

        session.AssignChannel(support);
        session.AssignQueue(supportQueue);

        session.ChannelId.ShouldBe(support);
        session.QueueId.ShouldBe(supportQueue);
        var connector = session.GetConnectorMetadata();
        connector.ShouldNotBeNull();
        connector.ConnectorName.ShouldBe("Telegram");
        connector.ExternalThreadId.ShouldBe("bot:42");
        connector.ExternalParticipantAddress.ShouldBe("42");
        connector.ConnectionId.ShouldBe(connectionId);
    }

    [Fact]
    public void Sales_team_sees_the_sales_channel_and_not_support()
    {
        var salesTeam = Guid.NewGuid();
        var supportTeam = Guid.NewGuid();
        var sales = NewChannel("Sales", salesTeam, Guid.NewGuid());
        var support = NewChannel("Support 1", supportTeam, Guid.NewGuid());
        sales.Enable();
        support.Enable();

        var visible = OperatorInboxChannels.ForInbox(new[] { sales, support }, new[] { salesTeam }, seesAllTeams: false);

        visible.Select(channel => channel.Name).ShouldBe(new[] { "Sales" });
        OperatorInboxChannels.ForTransfer(new[] { sales, support })
            .Select(channel => channel.Name)
            .ShouldBe(new[] { "Sales", "Support 1" });
    }

    [Fact]
    public void AssignContact_copies_through_the_mapper_and_rejects_an_empty_identifier()
    {
        var contactId = Guid.NewGuid();
        var session = NewSession();
        session.AssignContact(contactId);
        session.ContactId.ShouldBe(contactId);

        var mapper = new ChatApplicationMapper();
        mapper.ToDto(session).ContactId.ShouldBe(contactId);
        mapper.ToListDto(session).ContactId.ShouldBe(contactId);

        var error = Should.Throw<Volo.Abp.BusinessException>(() => session.AssignContact(Guid.Empty));
        error.Code.ShouldBe(ChatErrorCodes.ContactNotFound);
        session.ContactId.ShouldBe(contactId);
    }

    [Fact]
    public void Email_sender_uses_the_from_address()
    {
        var created = ChannelSenderContactRequests.TryFromInbound(
            ChannelNames.Email,
            "Ada@Example.com",
            "Ada",
            "Ada@Example.com",
            null,
            out var request);

        created.ShouldBeTrue();
        request.Email.ShouldBe("Ada@Example.com");
        request.TelegramUserId.ShouldBeNull();
        request.DisplayName.ShouldBe("Ada");
    }

    [Fact]
    public void Telegram_placeholder_visitor_does_not_request_a_contact()
    {
        ChannelSenderContactRequests.TryFromInbound(
            ChannelNames.Telegram,
            "42",
            "Ada",
            "telegram",
            null,
            out _).ShouldBeFalse();

        ChannelSenderContactRequests.TryFromInbound(
            ChannelNames.TelegramUser,
            null,
            null,
            "  99 ",
            "Ada",
            out var request).ShouldBeTrue();
        request.TelegramUserId.ShouldBe("99");
        request.Email.ShouldBeNull();
        request.DisplayName.ShouldBe("Ada");
    }

    [Fact]
    public void A_channel_without_a_queue_is_not_a_transfer_target()
    {
        var channel = NewChannel("Sales", Guid.NewGuid(), null);
        channel.Enable();

        OperatorInboxChannels.ForTransfer(new[] { channel }).ShouldBeEmpty();
    }

    [Fact]
    public void An_enabled_channel_with_a_saved_queue_is_a_transfer_target()
    {
        var queueId = Guid.NewGuid();
        var enabled = NewChannel("QA FB26b", Guid.NewGuid(), null);
        enabled.Update("QA FB26b", enabled.OwningTeamId, queueId, null, null, null, true);
        var disabled = NewChannel("Disabled", Guid.NewGuid(), queueId);
        var emptyQueue = NewChannel("No queue", Guid.NewGuid(), Guid.Empty);
        emptyQueue.Enable();

        var targets = OperatorInboxChannels.ForTransfer(new[] { enabled, disabled, emptyQueue });

        targets.Select(channel => channel.Id).ShouldBe(new[] { enabled.Id });
        targets[0].DefaultQueueId.ShouldBe(queueId);
    }

    private static Channel NewChannel(string name, Guid teamId, Guid? queueId)
    {
        return new Channel(Guid.NewGuid(), Guid.NewGuid(), name, teamId, queueId, null, null, null);
    }

    [Fact]
    public void Bot_connection_dto_does_not_expose_the_token()
    {
        var names = typeof(TelegramBotConnectionDto).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .ToList();
        names.ShouldContain(nameof(TelegramBotConnectionDto.HasToken));
        names.ShouldNotContain("BotToken");
        names.ShouldNotContain("EncryptedSecrets");
        names.ShouldNotContain("WebhookSecret");
    }

    [Fact]
    public void Deleting_a_queue_clears_the_channel_default_so_transfer_drops_it()
    {
        var queueId = Guid.NewGuid();
        var channel = NewChannel("QA FB26b", Guid.NewGuid(), queueId);
        channel.Enable();

        OperatorQueueReferences.Unlink(new[] { channel }, queueId);

        channel.DefaultQueueId.ShouldBeNull();
        OperatorInboxChannels.ForTransfer(new[] { channel }).ShouldBeEmpty();
        File.ReadAllText(FindChannelsPage()).ShouldContain("DeleteSelectedQueueAsync");
        File.ReadAllText(FindChannelsPage()).ShouldContain("Channels:DeleteQueue");
    }

    private static string FindChannelsPage()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "suficom",
                "src",
                "SufiChain.SufiPlatform.SufiCom.Blazor",
                "Pages",
                "Admin",
                "Channels.razor");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Channels.razor");
    }

    private static ChatSession NewSession()
    {
        return new ChatSession(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Support",
            AccessMode.Internal,
            ConversationKind.Support,
            ChannelOrigin.Web);
    }
}
