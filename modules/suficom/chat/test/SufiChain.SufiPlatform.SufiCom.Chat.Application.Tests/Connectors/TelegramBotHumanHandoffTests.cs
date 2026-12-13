using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Channels.Inbound;
using SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Features;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Application.Tests.Connectors;

public class TelegramBotHumanHandoffTests
{
    private const string Token = "123456:SECRET-TOKEN";

    [Fact]
    public async Task A_signed_channel_bot_message_is_ingested_without_the_token()
    {
        var connectionId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var harness = Create(connectionId, tenantId, secret: "webhook-secret", enabled: true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.TelegramChannel).Returns(true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.Channels).Returns(true);
        harness.Bindings.FindAsync(ChannelConnectorType.TelegramBot, connectionId.ToString("D"), Arg.Any<CancellationToken>())
            .Returns(new ChannelAccountBinding
            {
                ChannelId = Guid.NewGuid(),
                QueueId = Guid.NewGuid(),
                ChannelName = "Support 1",
                IsEnabled = true
            });
        IngestInboundChannelMessageInput? captured = null;
        harness.Ingestor.IngestAsync(Arg.Do<IngestInboundChannelMessageInput>(input => captured = input))
            .Returns(new IngestInboundChannelMessageResult
            {
                SessionId = Guid.NewGuid(),
                MessageId = Guid.NewGuid(),
                CreatedNewSession = true
            });

        var result = await harness.Handoff.TryAcceptAsync(new TelegramBotHumanUpdate
        {
            ConnectionId = connectionId,
            TenantId = tenantId,
            WebhookSecret = "webhook-secret",
            RawJson = """{"message":{"message_id":4,"text":"سلام","from":{"id":9,"first_name":"Sara"},"chat":{"id":77}}}"""
        });

        result.Handled.ShouldBeTrue();
        result.Authorized.ShouldBeTrue();
        captured.ShouldNotBeNull();
        captured.ConnectorName.ShouldBe(ChannelNames.Telegram);
        captured.ConnectionId.ShouldBe(connectionId);
        captured.Body.ShouldBe("سلام");
        captured.Body.ShouldNotContain(Token);
        captured.ExternalThreadId.ShouldNotContain(Token);
        captured.AttachmentFileIds.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_group_message_opens_a_console_thread_for_that_chat_and_tenant()
    {
        var connectionId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var harness = Create(connectionId, tenantId, secret: "webhook-secret", enabled: true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.TelegramChannel).Returns(true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.Channels).Returns(true);
        harness.Bindings.FindAsync(ChannelConnectorType.TelegramBot, connectionId.ToString("D"), Arg.Any<CancellationToken>())
            .Returns(new ChannelAccountBinding
            {
                ChannelId = Guid.NewGuid(),
                QueueId = Guid.NewGuid(),
                ChannelName = "Support 1",
                IsEnabled = true
            });
        IngestInboundChannelMessageInput? captured = null;
        harness.Ingestor.IngestAsync(Arg.Do<IngestInboundChannelMessageInput>(input => captured = input))
            .Returns(new IngestInboundChannelMessageResult
            {
                SessionId = Guid.NewGuid(),
                MessageId = Guid.NewGuid(),
                CreatedNewSession = true
            });

        var result = await harness.Handoff.TryAcceptAsync(new TelegramBotHumanUpdate
        {
            ConnectionId = connectionId,
            TenantId = tenantId,
            WebhookSecret = "webhook-secret",
            RawJson = """
                {"message":{"message_id":4,"text":"hello from the group","from":{"id":9,"first_name":"Sara"},"chat":{"id":-100555,"title":"Sufi QA Test Chat","type":"supergroup"}}}
                """
        });

        result.Handled.ShouldBeTrue();
        result.Authorized.ShouldBeTrue();
        captured.ShouldNotBeNull();
        captured.ConnectorName.ShouldBe(ChannelNames.Telegram);
        captured.ConnectionId.ShouldBe(connectionId);
        captured.ExternalThreadId.ShouldBe(BotTelegramThread.Create(connectionId, "-100555"));
        captured.Title.ShouldBe("Sufi QA Test Chat");
        captured.Body.ShouldBe("hello from the group");
        captured.ExternalParticipantAddress.ShouldBe("-100555");
        harness.Tenant.Received().Change(tenantId, Arg.Any<string?>());
    }

    [Fact]
    public async Task The_iran_bridge_writes_a_signed_update_and_rejects_a_bad_hmac()
    {
        var connectionId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var harness = Create(connectionId, tenantId, secret: "webhook-secret", enabled: true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.TelegramChannel).Returns(true);
        harness.Features.IsEnabledAsync(SufiComFeatures.Names.Channels).Returns(true);
        harness.Bindings.FindAsync(ChannelConnectorType.TelegramBot, connectionId.ToString("D"), Arg.Any<CancellationToken>())
            .Returns(new ChannelAccountBinding
            {
                ChannelId = Guid.NewGuid(),
                QueueId = Guid.NewGuid(),
                ChannelName = "Support 1",
                IsEnabled = true
            });
        IngestInboundChannelMessageInput? captured = null;
        harness.Ingestor.IngestAsync(Arg.Do<IngestInboundChannelMessageInput>(input => captured = input))
            .Returns(new IngestInboundChannelMessageResult
            {
                SessionId = Guid.NewGuid(),
                MessageId = Guid.NewGuid(),
                CreatedNewSession = true
            });

        const string sharedKey = "0123456789abcdef0123456789abcdef";
        var raw = """{"message":{"message_id":4,"text":"hello from the group","from":{"id":9,"first_name":"Sara"},"chat":{"id":-100555,"title":"Sufi QA Test Chat","type":"supergroup"}}}""";
        var body = Encoding.UTF8.GetBytes(raw);
        var path = $"/api/suficom/channels/telegram/bridge/{connectionId:D}";
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = TelegramHmac.ComputeSignature("POST", path, timestamp, body, sharedKey);

        var accepted = await PostBridgeAsync(harness.Handoff, connectionId, path, body, sharedKey, signature, timestamp);
        accepted.ShouldBeOfType<OkResult>();
        captured.ShouldNotBeNull();
        captured.ConnectorName.ShouldBe(ChannelNames.Telegram);
        captured.ConnectionId.ShouldBe(connectionId);
        captured.ExternalThreadId.ShouldBe(BotTelegramThread.Create(connectionId, "-100555"));
        captured.Title.ShouldBe("Sufi QA Test Chat");
        captured.Body.ShouldBe("hello from the group");

        var rejected = await AuthorizeBridgeAsync(path, body, sharedKey, new string('0', signature.Length), timestamp);
        rejected.ShouldBeOfType<UnauthorizedResult>();
        await harness.Ingestor.Received(1).IngestAsync(Arg.Any<IngestInboundChannelMessageInput>());
    }

    private static async Task<IActionResult> PostBridgeAsync(
        ITelegramBotHumanHandoff handoff,
        Guid bindingId,
        string path,
        byte[] body,
        string sharedKey,
        string signature,
        string timestamp)
    {
        var httpContext = BridgeContext(path, body, sharedKey, signature, timestamp);
        var authorized = await AuthorizeBridgeAsync(httpContext);
        if (authorized != null)
        {
            return authorized;
        }

        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetService<ITelegramBotHumanHandoff>().Returns(handoff);
        var controller = new TelegramBotWebhookController(
            Substitute.For<IBotChannelUpdateHandler>(),
            Substitute.For<ITelegramBotApiClient>(),
            Substitute.For<IBotTelegramCredentialReader>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext,
                RouteData = new RouteData(),
                ActionDescriptor = new ControllerActionDescriptor()
            },
            LazyServiceProvider = lazy
        };
        return await controller.BridgeAsync(bindingId);
    }

    private static Task<IActionResult?> AuthorizeBridgeAsync(
        string path,
        byte[] body,
        string sharedKey,
        string signature,
        string timestamp)
    {
        return AuthorizeBridgeAsync(BridgeContext(path, body, sharedKey, signature, timestamp));
    }

    private static async Task<IActionResult?> AuthorizeBridgeAsync(HttpContext httpContext)
    {
        var actionContext = new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor());
        var filterContext = new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
        await new TelegramBotBridgeHmacAttribute().OnAuthorizationAsync(filterContext);
        return filterContext.Result;
    }

    private static DefaultHttpContext BridgeContext(
        string path,
        byte[] body,
        string sharedKey,
        string signature,
        string timestamp)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ForeignHost:Hmac:SharedKey"] = sharedKey
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        var httpContext = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.Path = path;
        httpContext.Request.Body = new MemoryStream(body);
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.Headers[TelegramBotWebhookController.SecretHeader] = "webhook-secret";
        httpContext.Request.Headers[TelegramHmac.SignatureHeader] = signature;
        httpContext.Request.Headers[TelegramHmac.TimestampHeader] = timestamp;
        return httpContext;
    }

    [Fact]
    public async Task A_bad_secret_does_not_ingest()
    {
        var connectionId = Guid.NewGuid();
        var harness = Create(connectionId, Guid.NewGuid(), secret: "webhook-secret", enabled: true);

        var result = await harness.Handoff.TryAcceptAsync(new TelegramBotHumanUpdate
        {
            ConnectionId = connectionId,
            WebhookSecret = "wrong",
            RawJson = """{"message":{"text":"سلام","chat":{"id":77}}}"""
        });

        result.Handled.ShouldBeTrue();
        result.Found.ShouldBeTrue();
        result.Authorized.ShouldBeFalse();
        await harness.Ingestor.DidNotReceive().IngestAsync(Arg.Any<IngestInboundChannelMessageInput>());
    }

    [Fact]
    public async Task An_unknown_binding_falls_through_to_the_chatbot_path()
    {
        var harness = Create(Guid.NewGuid(), Guid.NewGuid(), secret: "webhook-secret", enabled: true, found: false);
        var result = await harness.Handoff.TryAcceptAsync(new TelegramBotHumanUpdate
        {
            ConnectionId = Guid.NewGuid(),
            WebhookSecret = "webhook-secret",
            RawJson = "{}"
        });

        result.Handled.ShouldBeFalse();
        await harness.Ingestor.DidNotReceive().IngestAsync(Arg.Any<IngestInboundChannelMessageInput>());
    }

    private static Fixture Create(Guid connectionId, Guid tenantId, string secret, bool enabled, bool found = true)
    {
        var connections = Substitute.For<IRepository<TelegramBotConnection, Guid>>();
        var encryption = Substitute.For<IStringEncryptionService>();
        var dataFilter = Substitute.For<IDataFilter>();
        dataFilter.Disable<IMultiTenant>().Returns(Substitute.For<IDisposable>());
        var currentTenant = Substitute.For<ICurrentTenant>();
        currentTenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        currentTenant.Change(Arg.Any<Guid?>(), Arg.Any<string?>()).Returns(Substitute.For<IDisposable>());
        var features = Substitute.For<IFeatureChecker>();
        var bindings = Substitute.For<IChannelAccountBindingLookup>();
        var ingestor = Substitute.For<IChannelInboundMessageIngestor>();
        var api = Substitute.For<ITelegramBotApiClient>();
        var files = Substitute.For<IFileStorageIntegrationService>();
        var realtime = Substitute.For<SufiChain.SufiPlatform.SufiCom.Chat.Realtime.IChatRealtimeNotifier>();
        if (found)
        {
            var connection = new TelegramBotConnection(connectionId, tenantId, "Support bot", "cipher-text");
            if (enabled)
            {
                connection.Enable();
            }

            connections.FindAsync(connectionId, cancellationToken: Arg.Any<CancellationToken>()).Returns(connection);
            encryption.Decrypt("cipher-text").Returns(TelegramBotSecrets.Pack(Token, secret));
        }

        var handoff = new TelegramBotHumanHandoff(
            connections,
            encryption,
            dataFilter,
            currentTenant,
            features,
            bindings,
            ingestor,
            api,
            files,
            realtime,
            Options.Create(new TelegramBotOptions()),
            NullLogger<TelegramBotHumanHandoff>.Instance);
        return new Fixture(handoff, features, bindings, ingestor, currentTenant);
    }

    private sealed class Fixture
    {
        public Fixture(
            TelegramBotHumanHandoff handoff,
            IFeatureChecker features,
            IChannelAccountBindingLookup bindings,
            IChannelInboundMessageIngestor ingestor,
            ICurrentTenant tenant)
        {
            Handoff = handoff;
            Features = features;
            Bindings = bindings;
            Ingestor = ingestor;
            Tenant = tenant;
        }

        public TelegramBotHumanHandoff Handoff { get; }

        public IFeatureChecker Features { get; }

        public IChannelAccountBindingLookup Bindings { get; }

        public IChannelInboundMessageIngestor Ingestor { get; }

        public ICurrentTenant Tenant { get; }
    }
}
