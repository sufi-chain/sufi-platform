using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom;

public class ChannelContractTests
{
    [Fact]
    public void Channel_stores_the_C0_fields_and_stays_disabled_until_enabled()
    {
        var teamId = Guid.NewGuid();
        var queueId = Guid.NewGuid();
        var botId = Guid.NewGuid();
        var channel = new Channel(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Support",
            teamId,
            queueId,
            botId,
            "Support desk",
            "Sufi support");

        channel.Name.ShouldBe("Support");

        var trimmed = new Channel(Guid.NewGuid(), Guid.NewGuid(), "  Support  ", null, null, null, null, null);
        trimmed.Name.ShouldBe("Support");
        channel.OwningTeamId.ShouldBe(teamId);
        channel.DefaultQueueId.ShouldBe(queueId);
        channel.BotId.ShouldBe(botId);
        channel.DisplayName.ShouldBe("Support desk");
        channel.Signature.ShouldBe("Sufi support");
        channel.IsEnabled.ShouldBeFalse();

        channel.Enable();
        channel.IsEnabled.ShouldBeTrue();
        channel.Disable();
        channel.IsEnabled.ShouldBeFalse();
    }

    [Fact]
    public void One_external_account_belongs_to_exactly_one_channel()
    {
        var registry = new ChannelAccountRegistry();
        var first = new Channel(Guid.NewGuid(), null, "Telegram", null, null, null, null, null);
        var second = new Channel(Guid.NewGuid(), null, "Mailbox", null, null, null, null, null);

        first.Bind(Guid.NewGuid(), ChannelConnectorType.TelegramUser, "user-42", registry);
        first.Connectors.Single().ExternalAccountKey.ShouldBe("user-42");
        first.Connectors.Single().ConnectorType.ShouldBe(ChannelConnectorType.TelegramUser);

        var error = Should.Throw<BusinessException>(() =>
            second.Bind(Guid.NewGuid(), ChannelConnectorType.TelegramUser, "user-42", registry));
        error.Code.ShouldBe(SufiComDomainErrorCodes.ExternalAccountAlreadyBound);
        second.Connectors.ShouldBeEmpty();

        second.Bind(Guid.NewGuid(), ChannelConnectorType.EmailMailbox, "support@example.com", registry);
        second.Connectors.Single().ConnectorType.ShouldBe(ChannelConnectorType.EmailMailbox);
    }

    [Fact]
    public void The_same_bot_or_live_chat_account_cannot_belong_to_two_channels()
    {
        var botId = Guid.NewGuid();
        var inboxId = Guid.NewGuid();
        ChannelAccountKey.Normalize(ChannelConnectorType.TelegramBot, botId.ToString("N")).ShouldBe(botId.ToString("D"));
        ChannelAccountKey.Normalize(ChannelConnectorType.LiveChatInbox, inboxId.ToString("N")).ShouldBe(inboxId.ToString("D"));

        var registry = new ChannelAccountRegistry();
        var sales = new Channel(Guid.NewGuid(), null, "Sales", null, null, null, null, null);
        var support = new Channel(Guid.NewGuid(), null, "Support", null, null, null, null, null);
        sales.Bind(Guid.NewGuid(), ChannelConnectorType.TelegramBot, botId.ToString("D"), registry);
        sales.Bind(Guid.NewGuid(), ChannelConnectorType.LiveChatInbox, inboxId.ToString("D"), registry);

        var botError = Should.Throw<BusinessException>(() =>
            support.Bind(Guid.NewGuid(), ChannelConnectorType.TelegramBot, botId.ToString("D"), registry));
        botError.Code.ShouldBe(SufiComDomainErrorCodes.ExternalAccountAlreadyBound);
        var inboxError = Should.Throw<BusinessException>(() =>
            support.Bind(Guid.NewGuid(), ChannelConnectorType.LiveChatInbox, inboxId.ToString("D"), registry));
        inboxError.Code.ShouldBe(SufiComDomainErrorCodes.ExternalAccountAlreadyBound);
    }

    [Fact]
    public void Update_replaces_the_saved_fields_and_the_enabled_flag()
    {
        var channel = new Channel(Guid.NewGuid(), null, "Old", null, null, null, null, null);
        var teamId = Guid.NewGuid();
        var queueId = Guid.NewGuid();
        var botId = Guid.NewGuid();

        channel.Update("  Inbox  ", teamId, queueId, botId, "  Desk  ", "  Thanks  ", true);

        channel.Name.ShouldBe("Inbox");
        channel.OwningTeamId.ShouldBe(teamId);
        channel.DefaultQueueId.ShouldBe(queueId);
        channel.BotId.ShouldBe(botId);
        channel.DisplayName.ShouldBe("Desk");
        channel.Signature.ShouldBe("Thanks");
        channel.IsEnabled.ShouldBeTrue();
    }

    [Fact]
    public void Empty_identifiers_are_stored_as_unset()
    {
        var channel = new Channel(
            Guid.NewGuid(),
            null,
            "Support",
            Guid.Empty,
            Guid.Empty,
            Guid.Empty,
            "   ",
            "   ");

        channel.OwningTeamId.ShouldBeNull();
        channel.DefaultQueueId.ShouldBeNull();
        channel.BotId.ShouldBeNull();
        channel.DisplayName.ShouldBeNull();
        channel.Signature.ShouldBeNull();
    }

    [Fact]
    public void Operator_queue_trims_its_name()
    {
        var tenantId = Guid.NewGuid();
        var queue = new OperatorQueue(Guid.NewGuid(), tenantId, "  Front desk  ");

        queue.TenantId.ShouldBe(tenantId);
        queue.Name.ShouldBe("Front desk");
    }

    [Fact]
    public void Ownership_allows_the_same_tenant_and_rejects_another()
    {
        var tenantId = Guid.NewGuid();

        ChannelOwnership.Ensure(tenantId, tenantId, SufiComDomainErrorCodes.ChannelNotFound);
        ChannelOwnership.Ensure(null, null, SufiComDomainErrorCodes.ChannelNotFound);

        var error = Should.Throw<BusinessException>(() =>
            ChannelOwnership.Ensure(tenantId, Guid.NewGuid(), SufiComDomainErrorCodes.ChannelNotFound));
        error.Code.ShouldBe(SufiComDomainErrorCodes.ChannelNotFound);
    }
}

