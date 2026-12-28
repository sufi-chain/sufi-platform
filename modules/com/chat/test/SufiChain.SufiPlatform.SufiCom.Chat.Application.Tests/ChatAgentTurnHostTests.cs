using Microsoft.Extensions.Configuration;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class ChatAgentTurnHostTests
{
    [Fact]
    public void Panel_host_does_not_handle_turns_unless_the_option_says_so()
    {
        ChatAgentTurnHost.HandlesTurns(configuration: null, ChatAgentTurnHost.PanelHostApplicationName, entryAssemblyName: null)
            .ShouldBeFalse();
        ChatAgentTurnHost.HandlesTurns(configuration: null, applicationName: null, ChatAgentTurnHost.PanelHostApplicationName)
            .ShouldBeFalse();
        ChatAgentTurnHost.HandlesTurns(configuration: null, "SufiChane.SufiPlatform.Blazor.WebApp", entryAssemblyName: null)
            .ShouldBeTrue();

        var forcedOff = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatAgentTurns:Enabled"] = "false"
            })
            .Build();
        ChatAgentTurnHost.HandlesTurns(forcedOff, "SufiChane.SufiPlatform.Blazor.WebApp", entryAssemblyName: null)
            .ShouldBeFalse();

        var forcedOn = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ChatAgentTurns:Enabled"] = "true"
            })
            .Build();
        ChatAgentTurnHost.HandlesTurns(forcedOn, ChatAgentTurnHost.PanelHostApplicationName, entryAssemblyName: null)
            .ShouldBeTrue();
    }

    [Fact]
    public void A_retried_event_uses_the_user_message_id_as_the_reply_operation()
    {
        var messageId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var eventId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        ChatAssistantReplyIdentity.OperationId(messageId, eventId).ShouldBe(messageId);
        ChatAssistantReplyIdentity.OperationId(Guid.Empty, eventId).ShouldBe(eventId);

        var handler = File.ReadAllText(FindHandler());
        var uses = handler.Split("ChatAssistantReplyIdentity.OperationId").Length - 1;
        uses.ShouldBe(2);
        handler.ShouldContain("saved.AlreadyStored");
    }

    [Fact]
    public void The_turn_handler_returns_before_it_claims_the_event()
    {
        var handler = File.ReadAllText(FindHandler());
        var gate = handler.IndexOf("!HandlesAgentTurns", StringComparison.Ordinal);
        var enqueue = handler.IndexOf("TurnQueue.Enqueue", gate, StringComparison.Ordinal);
        gate.ShouldBeGreaterThan(0);
        enqueue.ShouldBeGreaterThan(gate);
    }

    private static string FindHandler()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "com", "chat")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return Path.Combine(
            dir!.FullName,
            "modules",
            "com",
            "chat",
            "src",
            "SufiChain.SufiPlatform.SufiCom.Chat.Application",
            "Messages",
            "ChatAssistantMessageHandler.cs");
    }
}
