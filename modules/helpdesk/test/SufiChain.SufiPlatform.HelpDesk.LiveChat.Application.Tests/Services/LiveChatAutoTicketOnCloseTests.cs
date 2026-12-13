using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Services;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Ticketing;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

public class LiveChatAutoTicketOnCloseTests
{
    [Fact]
    public async Task Close_AutoCreateOn_CreatesOneTicket()
    {
        var bridge = AvailableBridge(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var profile = Profile();
        var closer = new LiveChatAutoTicketOnClose(bridge, Substitute.For<ILogger>());

        LiveChatAutoTicketOnClose.ShouldCreate(true).ShouldBeTrue();
        await closer.TryAsync(profile);

        profile.ExtraProperties[LiveChatAutoTicketOnClose.TicketIdKey]
            .ShouldBe(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        await bridge.Received(1).CreateFromChatAsync(Arg.Any<CreateTicketFromChatRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Close_AutoCreateOn_AlreadyLinked_NoSecondTicket()
    {
        var bridge = AvailableBridge(Guid.NewGuid());
        var profile = Profile();
        profile.ExtraProperties[LiveChatAutoTicketOnClose.TicketIdKey] = Guid.NewGuid();
        var closer = new LiveChatAutoTicketOnClose(bridge, Substitute.For<ILogger>());

        await closer.TryAsync(profile);

        await bridge.DidNotReceive().CreateFromChatAsync(Arg.Any<CreateTicketFromChatRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Close_AutoCreateOff_NoTicket()
    {
        LiveChatAutoTicketOnClose.ShouldCreate(false).ShouldBeFalse();
    }

    [Fact]
    public async Task Close_TicketingUnavailable_ClosesWithoutError()
    {
        var bridge = Substitute.For<ILiveChatTicketBridge>();
        bridge.IsAvailable.Returns(false);
        var profile = Profile();
        var closer = new LiveChatAutoTicketOnClose(bridge, Substitute.For<ILogger>());

        await closer.TryAsync(profile);

        profile.ExtraProperties.ContainsKey(LiveChatAutoTicketOnClose.TicketIdKey).ShouldBeFalse();
        await bridge.DidNotReceive().CreateFromChatAsync(Arg.Any<CreateTicketFromChatRequest>(), Arg.Any<CancellationToken>());
    }

    private static ILiveChatTicketBridge AvailableBridge(Guid ticketId)
    {
        var bridge = Substitute.For<ILiveChatTicketBridge>();
        bridge.IsAvailable.Returns(true);
        bridge.CreateFromChatAsync(Arg.Any<CreateTicketFromChatRequest>(), Arg.Any<CancellationToken>())
            .Returns(new CreatedTicketFromChatResult
            {
                IsAvailable = true,
                Created = true,
                TicketId = ticketId
            });
        return bridge;
    }

    private static LiveChatSessionProfile Profile() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), isAnonymous: true, "Visitor", null);
}
