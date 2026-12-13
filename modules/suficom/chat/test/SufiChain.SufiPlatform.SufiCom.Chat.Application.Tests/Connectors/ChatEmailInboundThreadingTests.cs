using NSubstitute;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Chat.Connectors;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Connectors;

public class ChatEmailInboundThreadingTests
{
    [Fact]
    public async Task ChatEmailInbound_ReplyWithInReplyTo_AppendsToOriginalSession()
    {
        var tenant = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
        var session = Session(tenant, "gmail-thread", "f875f8213ba0451b8f1aa9d292c13ba6@sufichain.com");
        var repository = Substitute.For<IChatSessionRepository>();
        repository.FindEmailSessionByReferenceAsync(
                ChannelNames.Email,
                Arg.Any<IReadOnlyCollection<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(session);

        var match = await new ChatEmailInboundThreadResolver(repository).ResolveOwnerAsync(
            tenantId: null,
            messageId: "reply@gmail.com",
            inReplyTo: "<f875f8213ba0451b8f1aa9d292c13ba6@sufichain.com>",
            references: null);

        Assert.True(match.FoundExisting);
        Assert.Equal(tenant, match.OwningTenantId);
        Assert.Equal("gmail-thread", match.ExternalThreadId);
    }

    [Fact]
    public async Task ChatEmailInbound_ReplyFetchedByHostPoller_ThreadsIntoOwningTenantSession()
    {
        var tenant = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
        var session = Session(tenant, "demo-thread", "outbound@sufichain.com");
        var repository = Substitute.For<IChatSessionRepository>();
        repository.FindEmailSessionByReferenceAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyCollection<string>>(),
                Arg.Any<CancellationToken>())
            .Returns(session);

        var match = await new ChatEmailInboundThreadResolver(repository).ResolveOwnerAsync(
            tenantId: null,
            messageId: "customer-reply@gmail.com",
            inReplyTo: "outbound@sufichain.com",
            references: null);

        Assert.Equal(tenant, match.OwningTenantId);
        Assert.NotEqual(Guid.Empty, match.OwningTenantId);
        Assert.True(match.FoundExisting);
    }

    [Fact]
    public async Task ChatEmailInbound_ReferencesOnly_Threads()
    {
        var session = Session(Guid.NewGuid(), "ref-thread", "kept@sufichain.com");
        var repository = Substitute.For<IChatSessionRepository>();
        repository.FindEmailSessionByReferenceAsync(
                Arg.Any<string>(),
                Arg.Is<IReadOnlyCollection<string>>(ids => ids.Contains("kept@sufichain.com")),
                Arg.Any<CancellationToken>())
            .Returns(session);

        var match = await new ChatEmailInboundThreadResolver(repository).ResolveOwnerAsync(
            tenantId: session.TenantId,
            messageId: "new@gmail.com",
            inReplyTo: null,
            references: "<kept@sufichain.com>");

        Assert.True(match.FoundExisting);
        Assert.Equal("ref-thread", match.ExternalThreadId);
    }

    [Fact]
    public async Task ChatEmailInbound_UnknownInReplyTo_CreatesNewSession()
    {
        var repository = Substitute.For<IChatSessionRepository>();
        repository.FindEmailSessionByReferenceAsync(
                Arg.Any<string>(),
                Arg.Any<IReadOnlyCollection<string>>(),
                Arg.Any<CancellationToken>())
            .Returns((ChatSession?)null);

        var match = await new ChatEmailInboundThreadResolver(repository).ResolveOwnerAsync(
            tenantId: null,
            messageId: "brand-new@gmail.com",
            inReplyTo: "nobody@example.com",
            references: null);

        Assert.False(match.FoundExisting);
        Assert.Null(match.OwningTenantId);
        Assert.False(string.IsNullOrWhiteSpace(match.ExternalThreadId));
    }

    [Fact]
    public void Stored_outbound_message_id_matches_a_reply()
    {
        var session = Session(Guid.NewGuid(), "thread-1", "outbound@sufichain.com");
        Assert.True(session.MatchesEmailReference(
            ChannelNames.Email,
            new[] { "reply@gmail.com", "outbound@sufichain.com" }));
        Assert.False(session.MatchesEmailReference(
            ChannelNames.Email,
            new[] { "other@gmail.com" }));
    }

    private static ChatSession Session(Guid tenantId, string threadId, string lastMessageId)
    {
        return new ChatSession(
            Guid.NewGuid(),
            tenantId,
            "mail",
            AccessMode.PublicAnonymous,
            ConversationKind.Email,
            ChannelOrigin.Email,
            new ChannelSessionConnectorMetadata
            {
                ConnectorName = ChannelNames.Email,
                ExternalThreadId = threadId,
                LastExternalMessageId = lastMessageId
            });
    }
}
