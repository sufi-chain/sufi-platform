using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class TicketInboundEmailProcessorTests
{
    [Theory]
    [InlineData(InboundEmailProtocol.Imap)]
    [InlineData(InboundEmailProtocol.Pop3)]
    public async Task Process_ingests_unread_mail_into_ticket_intake(InboundEmailProtocol protocol)
    {
        var projectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var intake = new RecordingTicketIntake();
        var client = new FakeClient(
            new InboundEmailMessage
            {
                MessageId = "ticket-1@example.com",
                FromAddress = "customer@example.com",
                FromName = "Customer",
                Subject = "Billing issue",
                Body = "Please help"
            });
        var processor = new TicketInboundEmailProcessor(client, intake);
        var settings = new TicketEmailConnectorRuntimeSettings
        {
            Enabled = true,
            InboundEnabled = true,
            InboundProtocol = protocol,
            InboundHost = "mail.example.com",
            InboundPort = protocol == InboundEmailProtocol.Pop3 ? 995 : 993,
            InboundUseSsl = true,
            InboundUserName = "tickets@example.com",
            InboundPassword = "secret",
            ProjectId = projectId
        };

        await processor.ProcessAsync(settings);

        client.LastProtocol.ShouldBe(protocol);
        var message = intake.Messages.ShouldHaveSingleItem();
        message.MessageId.ShouldBe("ticket-1@example.com");
        message.Subject.ShouldBe("Billing issue");
        message.Body.ShouldBe("Please help");
        message.FromAddress.ShouldBe("customer@example.com");
        message.FromName.ShouldBe("Customer");
        message.ProjectId.ShouldBe(projectId);
    }

    [Fact]
    public async Task Process_skips_mail_that_is_missing_message_id_or_sender()
    {
        var intake = new RecordingTicketIntake();
        var client = new FakeClient(
            new InboundEmailMessage
            {
                MessageId = string.Empty,
                FromAddress = "customer@example.com",
                Subject = "Broken",
                Body = "Please help"
            },
            new InboundEmailMessage
            {
                MessageId = "ticket-2@example.com",
                FromAddress = "customer@example.com",
                Subject = "Billing issue",
                Body = "Please help"
            });
        var processor = new TicketInboundEmailProcessor(client, intake);

        await processor.ProcessAsync(new TicketEmailConnectorRuntimeSettings
        {
            Enabled = true,
            InboundEnabled = true,
            InboundProtocol = InboundEmailProtocol.Imap,
            InboundHost = "mail.example.com",
            InboundPort = 993,
            InboundUseSsl = true,
            InboundUserName = "tickets@example.com",
            InboundPassword = "secret"
        });

        intake.Messages.ShouldHaveSingleItem().MessageId.ShouldBe("ticket-2@example.com");
    }

    [Fact]
    public async Task Process_skips_when_inbound_is_not_configured()
    {
        var intake = new RecordingTicketIntake();
        var client = new FakeClient();
        var processor = new TicketInboundEmailProcessor(client, intake);

        await processor.ProcessAsync(new TicketEmailConnectorRuntimeSettings
        {
            Enabled = true,
            InboundEnabled = false,
            InboundProtocol = InboundEmailProtocol.Imap
        });

        intake.Messages.ShouldBeEmpty();
        client.CallCount.ShouldBe(0);
    }

    private sealed class RecordingTicketIntake : ITicketEmailIntake
    {
        public List<TicketEmailInboundMessage> Messages { get; } = new();

        public Task IngestAsync(TicketEmailInboundMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeClient : IInboundEmailClient
    {
        private readonly InboundEmailMessage[] _messages;

        public FakeClient(params InboundEmailMessage[] messages) => _messages = messages;

        public InboundEmailProtocol? LastProtocol { get; private set; }

        public int CallCount { get; private set; }

        public async Task ProcessUnreadAsync(
            EmailChannelConnectorRuntimeSettings settings,
            Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastProtocol = settings.InboundProtocol;
            foreach (var message in _messages)
            {
                await processMessageAsync(message, cancellationToken);
            }
        }

        public Task TestConnectionAsync(
            EmailChannelConnectorRuntimeSettings settings,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
