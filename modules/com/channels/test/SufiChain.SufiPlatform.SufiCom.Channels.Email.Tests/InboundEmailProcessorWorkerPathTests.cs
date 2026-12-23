using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Configuration;
using Volo.Abp.Application.Services;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

// sufi-chain#458: the inbound email worker runs with no user. It used to call the
// permission-protected IChannelInboundMessageAppService and failed with AbpAuthorizationException.
public class InboundEmailProcessorWorkerPathTests
{
    [Theory]
    [InlineData(InboundEmailProtocol.Imap)]
    [InlineData(InboundEmailProtocol.Pop3)]
    public async Task Worker_path_ingests_each_unread_email_through_the_ingestor(InboundEmailProtocol protocol)
    {
        var ingestor = new RecordingIngestor();
        var client = new FakeInboundEmailClient(
            new InboundEmailMessage
            {
                MessageId = "msg-002@example.com",
                InReplyTo = "msg-001@example.com",
                FromAddress = "visitor@example.com",
                FromName = "Visitor",
                Subject = "Order question",
                Body = "Hello"
            });
        var processor = new InboundEmailProcessor(
            client,
            ingestor,
            new FixedThreadResolver("msg-001@example.com"));

        var settings = InboundSettings();
        settings.InboundProtocol = protocol;
        await processor.ProcessAsync(settings, tenantId: null);

        client.LastProtocol.ShouldBe(protocol);
        var input = ingestor.Inputs.ShouldHaveSingleItem();
        input.ConnectorName.ShouldBe(ChannelNames.Email);
        input.ExternalThreadId.ShouldBe("msg-001@example.com");
        input.ExternalMessageId.ShouldBe("msg-002@example.com");
        input.InReplyToExternalMessageId.ShouldBe("msg-001@example.com");
        input.Title.ShouldBe("Order question");
        input.Body.ShouldBe("Hello");
        input.ConversationKind.ShouldBe(ConversationKind.Email);
        input.ExternalParticipantAddress.ShouldBe("visitor@example.com");
        input.Sender.AnonymousVisitorId.ShouldBe("visitor@example.com");
        input.Sender.SenderKind.ShouldBe(ChatMessageSenderKind.Visitor);
        input.Sender.UserId.ShouldBeNull();
    }

    [Fact]
    public async Task Processor_skips_mail_that_is_missing_message_id_or_sender()
    {
        var ingestor = new RecordingIngestor();
        var client = new FakeInboundEmailClient(
            new InboundEmailMessage
            {
                MessageId = string.Empty,
                FromAddress = "visitor@example.com",
                Subject = "Broken",
                Body = "Hello"
            },
            new InboundEmailMessage
            {
                MessageId = "msg-003@example.com",
                FromAddress = "visitor@example.com",
                Subject = "Order question",
                Body = "Hello"
            });
        var processor = new InboundEmailProcessor(
            client,
            ingestor,
            new FixedThreadResolver("msg-003@example.com"));

        await processor.ProcessAsync(InboundSettings(), tenantId: null);

        ingestor.Inputs.ShouldHaveSingleItem().ExternalMessageId.ShouldBe("msg-003@example.com");
    }

    [Fact]
    public void Pop3_deletes_from_the_end_so_unread_indexes_do_not_shift()
    {
        var source = File.ReadAllText(Find("MailKitChatInboundEmailClient.cs"));
        source.ShouldContain("for (var index = client.Count - 1; index >= 0; index--)");
        source.ShouldNotContain("for (var index = 0; index < client.Count; index++)");
    }

    [Fact]
    public void Processor_does_not_depend_on_the_permission_protected_app_service()
    {
        var parameterTypes = typeof(InboundEmailProcessor)
            .GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .ToList();

        parameterTypes.ShouldContain(typeof(IChannelInboundMessageIngestor));
        parameterTypes.ShouldNotContain(typeof(IChannelInboundMessageAppService));
    }

    [Fact]
    public void App_service_keeps_the_inbox_permission_and_the_ingestor_is_not_remote()
    {
        var appServiceAuthorize = typeof(ChatInboundMessageAppService)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .ToList();
        appServiceAuthorize.ShouldContain(attribute => attribute.Policy == ChatPermissions.Inbox.Manage);

        var ingestorType = typeof(ChatInboundMessageIngestor);
        ingestorType.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ShouldBeEmpty();
        typeof(IApplicationService).IsAssignableFrom(ingestorType).ShouldBeFalse();
        typeof(IRemoteService).IsAssignableFrom(ingestorType).ShouldBeFalse();
    }

    private static EmailChannelConnectorRuntimeSettings InboundSettings() => new()
    {
        Enabled = true,
        InboundEnabled = true,
        InboundProtocol = InboundEmailProtocol.Imap,
        InboundHost = "mail.example.com",
        InboundPort = 993,
        InboundUseSsl = true,
        InboundUserName = "inbox@example.com",
        InboundPassword = "secret"
    };

    private sealed class RecordingIngestor : IChannelInboundMessageIngestor
    {
        public List<IngestInboundChannelMessageInput> Inputs { get; } = new();

        public Task<IngestInboundChannelMessageResult> IngestAsync(IngestInboundChannelMessageInput input)
        {
            Inputs.Add(input);
            return Task.FromResult(new IngestInboundChannelMessageResult
            {
                SessionId = Guid.NewGuid(),
                MessageId = Guid.NewGuid(),
                CreatedNewSession = true
            });
        }
    }

    private sealed class FakeInboundEmailClient : IInboundEmailClient
    {
        private readonly InboundEmailMessage[] _messages;

        public FakeInboundEmailClient(params InboundEmailMessage[] messages) => _messages = messages;

        public InboundEmailProtocol? LastProtocol { get; private set; }

        public async Task ProcessUnreadAsync(
            EmailChannelConnectorRuntimeSettings settings,
            Func<InboundEmailMessage, CancellationToken, Task> processMessageAsync,
            CancellationToken cancellationToken = default)
        {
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

    private sealed class FixedThreadResolver : IEmailInboundThreadResolver
    {
        private readonly string _threadId;

        public FixedThreadResolver(string threadId) => _threadId = threadId;

        public Task<string> ResolveExternalThreadIdAsync(
            Guid? tenantId,
            string messageId,
            string? inReplyTo,
            string? references,
            CancellationToken cancellationToken = default) => Task.FromResult(_threadId);
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "com", "channels")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        return Directory.EnumerateFiles(
            Path.Combine(dir!.FullName, "modules", "com", "channels", "src"),
            fileName,
            SearchOption.AllDirectories).Single();
    }
}
