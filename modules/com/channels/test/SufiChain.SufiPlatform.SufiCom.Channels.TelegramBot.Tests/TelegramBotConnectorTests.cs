using System.Net;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiCom.Outbound;
using SufiChain.SufiPlatform.SufiCom.Channels.Metadata;
using SufiChain.SufiPlatform.SufiCom.Channels.Outbound;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.TelegramBot;

public class TelegramBotConnectorTests
{
    [Fact]
    public void Connector_name_is_the_bot_api_channel()
    {
        var connector = Connector();

        connector.Name.ShouldBe(ChannelNames.Telegram);
        connector.Name.ShouldNotBe(ChannelNames.TelegramUser);
        connector.ChannelOrigin.ShouldBe(ChannelOrigin.Telegram);
    }

    [Fact]
    public void Api_base_url_changes_the_upstream_host_and_the_relay_hides_the_token()
    {
        var direct = TelegramBotApiClient.BuildUri(
            new TelegramBotOptions { ApiBaseUrl = "https://bot.example" },
            "123:SECRET",
            "sendMessage");
        direct.Host.ShouldBe("bot.example");
        direct.AbsolutePath.ShouldBe("/bot123:SECRET/sendMessage");

        var relay = TelegramBotApiClient.BuildUri(
            new TelegramBotOptions
            {
                ApiBaseUrl = "https://api.telegram.org",
                RelayBaseUrl = "https://relay.example"
            },
            "123:SECRET",
            "sendMessage");
        relay.Host.ShouldBe("relay.example");
        relay.AbsolutePath.ShouldBe("/api/telegram-bot/relay");
        relay.AbsoluteUri.ShouldNotContain("SECRET");

        var body = JsonSerializer.Serialize(new TelegramBotApiClient.TelegramBotRelayBody
        {
            Method = "sendMessage",
            ApiBaseUrl = "https://api.telegram.org",
            Payload = JsonSerializer.Deserialize<JsonElement>("{\"chat_id\":\"1\",\"text\":\"سلام\"}")
        });
        body.ShouldNotContain("SECRET");
        body.ShouldContain("sendMessage");
    }

    [Fact]
    public void Outbound_transport_selects_direct_or_relay_for_the_same_bot_options()
    {
        var options = new TelegramBotOptions
        {
            ApiBaseUrl = "https://api.telegram.org",
            RelayBaseUrl = "https://relay.example"
        };

        var direct = TelegramBotApiClient.ResolveRequestUri(
            options,
            ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
            {
                Enabled = "false",
                BotRelayBaseUrl = options.RelayBaseUrl
            }),
            "123:SECRET",
            "sendMessage");
        direct.Host.ShouldBe("api.telegram.org");
        direct.AbsolutePath.ShouldBe("/bot123:SECRET/sendMessage");

        var urlOnly = TelegramBotApiClient.ResolveRequestUri(
            options,
            ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
            {
                BotRelayBaseUrl = options.RelayBaseUrl
            }),
            "123:SECRET",
            "sendMessage");
        urlOnly.Host.ShouldBe("api.telegram.org");

        var relay = TelegramBotApiClient.ResolveRequestUri(
            options,
            ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
            {
                Enabled = "true",
                BotRelayBaseUrl = options.RelayBaseUrl
            }),
            "123:SECRET",
            "sendMessage");
        relay.Host.ShouldBe("relay.example");
        relay.AbsolutePath.ShouldBe("/api/telegram-bot/relay");
        relay.AbsoluteUri.ShouldNotContain("SECRET");
    }

    [Fact]
    public async Task Relay_base_url_overrides_the_foreign_host_base_url_for_setWebhook_and_sendMessage()
    {
        const string sharedKey = "0123456789abcdef0123456789abcdef";
        var decision = ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
        {
            Enabled = "true",
            BaseUrl = "https://relay-a.example",
            PaymentsBaseUrl = "https://relay-a.example",
            BotRelayBaseUrl = "https://relay-b.example",
            SharedKey = sharedKey
        });
        decision.BotBaseUrl.ShouldBe("https://relay-b.example");
        decision.TelegramBaseUrl.ShouldBe("https://relay-a.example");

        var capture = new CaptureHandler();
        var client = new TelegramBotApiClient(
            new SingleClientFactory(new HttpClient(capture)),
            Options.Create(new TelegramBotOptions
            {
                WebhookUrl = "https://relay-b.example/api/telegram-bot/webhook/{bindingId}",
                RelayBaseUrl = "https://ignored-when-the-decision-wins.example"
            }),
            new FixedTransport(decision));
        var bindingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        await new TelegramWebhookSetupService(client, Options.Create(new TelegramBotOptions
        {
            WebhookUrl = "https://relay-b.example/api/telegram-bot/webhook/{bindingId}"
        })).SetWebhookAsync(new TelegramWebhookSetupRequest
        {
            BindingId = bindingId,
            TenantId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            BotToken = "123456:SECRET",
            WebhookSecret = "webhook-secret"
        });

        capture.Calls.Count.ShouldBe(1);
        capture.Calls[0].Uri.Host.ShouldBe("relay-b.example");
        capture.Calls[0].Uri.AbsolutePath.ShouldBe("/api/telegram-bot/relay");
        capture.Calls[0].Body.ShouldContain("setWebhook");
        capture.Calls[0].Body.ShouldContain(
            "https://relay-b.example/api/telegram-bot/webhook/11111111-1111-1111-1111-111111111111");
        capture.Calls[0].Body.ShouldNotContain("https://relay-a.example");
        capture.Calls[0].Body.ShouldNotContain("22222222-2222-2222-2222-222222222222");

        await client.CallAsync("123456:SECRET", "sendMessage", """{"chat_id":"-100555","text":"reply"}""");
        capture.Calls[1].Uri.GetLeftPart(UriPartial.Authority).ShouldBe("https://relay-b.example");
        capture.Calls[1].Uri.AbsolutePath.ShouldBe("/api/telegram-bot/relay");
        capture.Calls[1].Body.ShouldContain("sendMessage");
        capture.Calls[1].Body.ShouldContain("-100555");
    }

    [Fact]
    public async Task SetWebhook_does_nothing_until_a_webhook_url_is_configured()
    {
        var api = Substitute.For<ITelegramBotApiClient>();
        var setup = new TelegramWebhookSetupService(api, Options.Create(new TelegramBotOptions()));

        var status = await setup.SetWebhookAsync(new TelegramWebhookSetupRequest
        {
            BindingId = Guid.NewGuid(),
            BotToken = "123456:SECRET",
            WebhookSecret = "webhook-secret"
        });

        status.ShouldBe(TelegramWebhookSetupStatus.MissingWebhookUrl);
        await api.DidNotReceive().CallAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetWebhook_refuses_a_template_that_still_has_tenantId()
    {
        var api = Substitute.For<ITelegramBotApiClient>();
        var setup = new TelegramWebhookSetupService(api, Options.Create(new TelegramBotOptions
        {
            WebhookUrl = "https://relay.example/api/telegram-bot/webhook/{tenantId}/{bindingId}"
        }));

        var status = await setup.SetWebhookAsync(new TelegramWebhookSetupRequest
        {
            BindingId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            TenantId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            BotToken = "123456:SECRET",
            WebhookSecret = "webhook-secret"
        });

        status.ShouldBe(TelegramWebhookSetupStatus.InvalidWebhookUrl);
        await api.DidNotReceive().CallAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteWebhook_calls_deleteWebhook_and_can_be_repeated()
    {
        var api = Substitute.For<ITelegramBotApiClient>();
        var setup = new TelegramWebhookSetupService(api, Options.Create(new TelegramBotOptions()));

        await setup.DeleteWebhookAsync("123456:SECRET");
        await setup.DeleteWebhookAsync("123456:SECRET");
        await setup.DeleteWebhookAsync(" ");

        await api.Received(2).CallAsync(
            "123456:SECRET",
            "deleteWebhook",
            "{}",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Outbound_text_is_sent_without_putting_the_token_in_the_body()
    {
        var bindingId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var api = Substitute.For<ITelegramBotApiClient>();
        string? sent = null;
        api.CallAsync("123:SECRET", "sendMessage", Arg.Do<string>(body => sent = body), Arg.Any<CancellationToken>())
            .Returns("{\"ok\":true,\"result\":{\"message_id\":42}}");
        var credentials = Substitute.For<IBotTelegramCredentialReader>();
        credentials.FindAsync(bindingId, Arg.Any<CancellationToken>()).Returns(new BotTelegramCredential
        {
            BindingId = bindingId,
            BotToken = "123:SECRET"
        });
        var connector = Connector(api, credentials);

        var result = await connector.DispatchOutboundAsync(new DispatchOutboundChannelMessageInput
        {
            SessionId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Body = "سلام",
            SessionConnectorMetadata = new ChannelSessionConnectorMetadata
            {
                ConnectorName = ChannelNames.Telegram,
                ExternalThreadId = BotTelegramThread.Create(bindingId, "77")
            }
        });

        result.Succeeded.ShouldBeTrue();
        result.ExternalMessageId.ShouldBe("42");
        sent.ShouldNotBeNull();
        using var document = JsonDocument.Parse(sent);
        document.RootElement.GetProperty("chat_id").GetString().ShouldBe("77");
        document.RootElement.GetProperty("text").GetString().ShouldBe("سلام");
        sent.ShouldNotContain("SECRET");
    }

    [Fact]
    public async Task A_console_reply_is_sent_to_the_originating_group_chat()
    {
        var bindingId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var api = Substitute.For<ITelegramBotApiClient>();
        string? sent = null;
        api.CallAsync("123:SECRET", "sendMessage", Arg.Do<string>(body => sent = body), Arg.Any<CancellationToken>())
            .Returns("{\"ok\":true,\"result\":{\"message_id\":88}}");
        var credentials = Substitute.For<IBotTelegramCredentialReader>();
        credentials.FindAsync(bindingId, Arg.Any<CancellationToken>()).Returns(new BotTelegramCredential
        {
            BindingId = bindingId,
            BotToken = "123:SECRET"
        });

        var result = await Connector(api, credentials).DispatchOutboundAsync(new DispatchOutboundChannelMessageInput
        {
            SessionId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Body = "reply from the console",
            SessionConnectorMetadata = new ChannelSessionConnectorMetadata
            {
                ConnectorName = ChannelNames.Telegram,
                ExternalThreadId = BotTelegramThread.Create(bindingId, "-100555")
            }
        });

        result.Succeeded.ShouldBeTrue();
        result.ExternalMessageId.ShouldBe("88");
        sent.ShouldNotBeNull();
        using var document = JsonDocument.Parse(sent);
        document.RootElement.GetProperty("chat_id").GetString().ShouldBe("-100555");
        document.RootElement.GetProperty("text").GetString().ShouldBe("reply from the console");
        sent.ShouldNotContain("SECRET");
    }

    [Fact]
    public void Long_text_is_split_below_the_telegram_limit()
    {
        var parts = TelegramBotChannelConnector.Split(new string('a', 4001)).ToList();
        parts.Count.ShouldBe(2);
        parts[0].Length.ShouldBe(4000);
        parts[1].Length.ShouldBe(1);
    }

    [Fact]
    public void Updates_read_text_and_callback_queries()
    {
        using var message = JsonDocument.Parse("""{"message":{"text":"سلام","from":{"id":5},"chat":{"id":77}}}""");
        var text = TelegramUpdateReader.Read(message.RootElement);
        text.Text.ShouldBe("سلام");
        text.ChatId.ShouldBe("77");
        text.UserId.ShouldBe("5");

        using var group = JsonDocument.Parse("""
            {"message":{"message_id":4,"text":"hello from the group","from":{"id":9,"first_name":"Sara"},"chat":{"id":-100555,"title":"Sufi QA Test Chat","type":"supergroup"}}}
            """);
        var groupUpdate = TelegramUpdateReader.Read(group.RootElement);
        groupUpdate.ChatId.ShouldBe("-100555");
        groupUpdate.ChatTitle.ShouldBe("Sufi QA Test Chat");
        groupUpdate.ChatType.ShouldBe("supergroup");
        groupUpdate.Text.ShouldBe("hello from the group");

        using var callback = JsonDocument.Parse("""{"callback_query":{"id":"cq","data":"billing","from":{"id":5},"message":{"chat":{"id":77}}}}""");
        var choice = TelegramUpdateReader.Read(callback.RootElement);
        choice.CallbackData.ShouldBe("billing");
        choice.CallbackQueryId.ShouldBe("cq");
        choice.ChatId.ShouldBe("77");
    }

    [Fact]
    public void File_relay_uri_hides_the_token_and_unsafe_paths_are_rejected()
    {
        var relay = TelegramBotApiClient.ResolveFileUri(
            new TelegramBotOptions { ApiBaseUrl = "https://api.telegram.org" },
            ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
            {
                Enabled = "true",
                BotRelayBaseUrl = "https://relay.example"
            }),
            "123:SECRET",
            "sendPhoto",
            upload: true);
        relay.AbsoluteUri.ShouldBe("https://relay.example/api/telegram-bot/relay/file");
        relay.AbsoluteUri.ShouldNotContain("SECRET");

        var download = TelegramBotApiClient.ResolveFileUri(
            new TelegramBotOptions(),
            ForeignHostOutboundSelector.Decide(new ForeignHostOutboundInput
            {
                Enabled = "true",
                BotRelayBaseUrl = "https://relay.example"
            }),
            "123:SECRET",
            method: null,
            upload: false);
        download.AbsolutePath.ShouldBe("/api/telegram-bot/relay/download");
        download.AbsoluteUri.ShouldNotContain("SECRET");

        TelegramBotApiClient.IsSafeFilePath("photos/file_1.jpg").ShouldBeTrue();
        TelegramBotApiClient.IsSafeFilePath("../secret").ShouldBeFalse();
        TelegramBotApiClient.IsSafeFilePath("/etc/passwd").ShouldBeFalse();
        TelegramBotApiClient.IsSafeFilePath("https://evil.example/a").ShouldBeFalse();
        TelegramBotApiClient.MediaCall("image/jpeg", image: false).ShouldBe(("sendPhoto", "photo"));
        TelegramBotApiClient.MediaCall("image/svg+xml", image: false).ShouldBe(("sendDocument", "document"));
        TelegramBotApiClient.MediaCall("application/pdf", image: false).ShouldBe(("sendDocument", "document"));
    }

    [Fact]
    public void Updates_keep_the_largest_photo_and_the_caption()
    {
        using var message = JsonDocument.Parse("""
            {"message":{"caption":"نقشه","from":{"id":5,"first_name":"Sara"},"chat":{"id":77},"photo":[{"file_id":"small","file_size":10},{"file_id":"large","file_size":99}]}}
            """);
        var update = TelegramUpdateReader.Read(message.RootElement);
        update.Text.ShouldBe("نقشه");
        update.UserName.ShouldBe("Sara");
        update.Files.Count.ShouldBe(1);
        update.Files[0].FileId.ShouldBe("large");
        update.Files[0].IsImage.ShouldBeTrue();
        update.Files[0].FileSize.ShouldBe(99);
    }

    [Fact]
    public async Task Channel_bot_credentials_are_used_before_the_chatbot_reader()
    {
        var bindingId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var api = Substitute.For<ITelegramBotApiClient>();
        api.CallAsync("channel:SECRET", "sendMessage", Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns("{\"ok\":true,\"result\":{\"message_id\":7}}");
        var chatbot = Substitute.For<IBotTelegramCredentialReader>();
        chatbot.FindAsync(bindingId, Arg.Any<CancellationToken>()).Returns(new BotTelegramCredential
        {
            BindingId = bindingId,
            BotToken = "chatbot:OTHER"
        });
        var channel = Substitute.For<ITelegramBotConnectionCredentialSource>();
        channel.FindAsync(bindingId, Arg.Any<CancellationToken>()).Returns(new BotTelegramCredential
        {
            BindingId = bindingId,
            BotToken = "channel:SECRET"
        });
        var connector = Connector(api, chatbot, channel);

        var result = await connector.DispatchOutboundAsync(new DispatchOutboundChannelMessageInput
        {
            SessionId = Guid.NewGuid(),
            MessageId = Guid.NewGuid(),
            Body = "سلام",
            SessionConnectorMetadata = new ChannelSessionConnectorMetadata
            {
                ConnectorName = ChannelNames.Telegram,
                ExternalThreadId = BotTelegramThread.Create(bindingId, "77")
            }
        });

        result.Succeeded.ShouldBeTrue();
        await api.Received(1).CallAsync("channel:SECRET", "sendMessage", Arg.Any<string>(), Arg.Any<CancellationToken>());
        await api.DidNotReceive().CallAsync("chatbot:OTHER", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private static TelegramBotChannelConnector Connector(
        ITelegramBotApiClient? api = null,
        IBotTelegramCredentialReader? credentials = null,
        ITelegramBotConnectionCredentialSource? channelCredentials = null)
    {
        return new TelegramBotChannelConnector(
            api ?? Substitute.For<ITelegramBotApiClient>(),
            credentials ?? Substitute.For<IBotTelegramCredentialReader>(),
            channelCredentials ?? Substitute.For<ITelegramBotConnectionCredentialSource>(),
            Substitute.For<IFileStorageIntegrationService>());
    }

    private sealed class FixedTransport : IForeignHostOutboundTransport
    {
        public FixedTransport(ForeignHostOutboundDecision current) => Current = current;

        public ForeignHostOutboundDecision Current { get; }
    }

    private sealed class SingleClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public SingleClientFactory(HttpClient client) => _client = client;

        public HttpClient CreateClient(string name) => _client;
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public List<(Uri Uri, string Body)> Calls { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content == null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request.RequestUri!, body));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
            };
        }
    }
}
