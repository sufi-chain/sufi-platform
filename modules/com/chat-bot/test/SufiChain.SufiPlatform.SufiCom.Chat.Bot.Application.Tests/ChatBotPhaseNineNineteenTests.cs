using System.Text.Json;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.ETOs;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotPhaseNineNineteenTests
{
    [Fact]
    public void Thread_id_keeps_the_binding_and_the_chat()
    {
        var bindingId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var thread = BotTelegramThread.Create(bindingId, " 99001 ");

        thread.ShouldBe("tg:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee:99001");
        BotTelegramThread.TryReadBindingId(thread, out var readBinding).ShouldBeTrue();
        readBinding.ShouldBe(bindingId);
        BotTelegramThread.TryReadChatId(thread, out var chatId).ShouldBeTrue();
        chatId.ShouldBe("99001");
        BotTelegramThread.TryReadBindingId("telegram:1", out _).ShouldBeFalse();
    }

    [Fact]
    public void Webhook_secret_compare_rejects_empty_and_mismatched_values()
    {
        BotChannelSecrets.FixedEquals(null, "secret").ShouldBeFalse();
        BotChannelSecrets.FixedEquals("", "secret").ShouldBeFalse();
        BotChannelSecrets.FixedEquals("secret", "other").ShouldBeFalse();
        BotChannelSecrets.FixedEquals("secret", "secret").ShouldBeTrue();
    }

    [Fact]
    public void Stored_secrets_keep_a_plain_webhook_secret_and_a_token_together()
    {
        var encryption = new IdentityEncryption();
        var blob = BotChannelSecrets.Encrypt(encryption, "hook", "123:token");
        blob.ShouldNotBeNull();
        blob.ShouldNotContain("123:token");

        var secrets = BotChannelSecrets.Decrypt(encryption, blob);
        secrets.WebhookSecret.ShouldBe("hook");
        secrets.BotToken.ShouldBe("123:token");

        var plain = BotChannelSecrets.Encrypt(encryption, "hook-only", null);
        BotChannelSecrets.Decrypt(encryption, plain).WebhookSecret.ShouldBe("hook-only");
        BotChannelSecrets.Decrypt(encryption, plain).BotToken.ShouldBeNull();
    }

    [Fact]
    public void Approved_voice_transcript_drops_the_audio_buffer()
    {
        byte[]? audio = [1, 2, 3, 4];
        var text = ChatBotVoiceApproval.ApproveTranscript("  سلام  ", ref audio);

        audio.ShouldBeNull();
        text.ShouldBe("سلام");
        var request = new ChatBotAiCompletionRequest { UserText = text! };
        var json = JsonSerializer.Serialize(request);
        json.ShouldNotContain("audio");
        json.ShouldNotContain("blob");
        typeof(ChatBotAiCompletionRequest).GetProperties()
            .Any(property => property.Name.Contains("Audio", StringComparison.OrdinalIgnoreCase))
            .ShouldBeFalse();
    }

    [Fact]
    public async Task Ai_replies_use_the_approved_text_and_fall_back_when_the_feature_is_off()
    {
        var session = WaitingSession();
        var definition = new BotDefinition(session.BotDefinitionId, null, "Help", "help");
        definition.SetAiWorkspaceName("desk");
        var sessions = Substitute.For<IBotSessionStateRepository>();
        sessions.GetAsync(session.Id, true, Arg.Any<CancellationToken>()).Returns(session);
        var definitions = Substitute.For<IBotDefinitionRepository>();
        definitions.GetAsync(definition.Id, true, Arg.Any<CancellationToken>()).Returns(definition);

        ChatBotAiCompletionRequest? captured = null;
        var source = Substitute.For<IChatBotAiCompletionSource>();
        source.CompleteAsync(Arg.Do<ChatBotAiCompletionRequest>(request => captured = request), Arg.Any<CancellationToken>())
            .Returns(new ChatBotAiCompletionResult { Completed = true, Text = "  model answer  " });

        var enabled = new ChatBotAiReplyService(sessions, definitions);
        enabled.LazyServiceProvider = Lazy(aiReplies: true, source, localizer: false);
        var reply = await enabled.TryReplyAsync(session.Id, "سلام");

        reply.ShouldNotBeNull();
        reply.FromModel.ShouldBeTrue();
        reply.Text.ShouldBe("model answer");
        captured.ShouldNotBeNull();
        captured.UserText.ShouldBe("سلام");
        captured.WorkspaceName.ShouldBe("desk");
        JsonSerializer.Serialize(captured).ShouldNotContain("audio");

        var disabled = new ChatBotAiReplyService(sessions, definitions);
        disabled.LazyServiceProvider = Lazy(aiReplies: false, source, localizer: true);
        var fallback = await disabled.TryReplyAsync(session.Id, "سلام");
        fallback.ShouldNotBeNull();
        fallback.FromModel.ShouldBeFalse();
        fallback.Text.ShouldBe("fallback-text");
        await source.DidNotReceive().CompleteAsync(
            Arg.Is<ChatBotAiCompletionRequest>(request => request.UserText == "ignored"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_wrong_webhook_secret_is_not_authorized()
    {
        var harness = ChannelHarness.Create();
        var result = await harness.Orchestrator.AcceptAsync(new BotChannelUpdateInput
        {
            BindingId = harness.Binding.Id,
            TenantId = harness.TenantId,
            WebhookSecret = "wrong",
            ChatId = "42"
        });

        result.Found.ShouldBeTrue();
        result.Authorized.ShouldBeFalse();
        await harness.Chat.DidNotReceive().FindSessionIdByExternalThreadAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task A_callback_advances_the_same_bot_flow()
    {
        var harness = ChannelHarness.Create();
        var result = await harness.Orchestrator.AcceptAsync(new BotChannelUpdateInput
        {
            BindingId = harness.Binding.Id,
            TenantId = harness.TenantId,
            WebhookSecret = ChannelHarness.Secret,
            ChatId = "42",
            CallbackData = "billing",
            TelegramUserId = harness.Session.AnonymousVisitorId
        });

        result.Authorized.ShouldBeTrue();
        result.ExternalThreadId.ShouldBe(BotTelegramThread.Create(harness.Binding.Id, "42"));
        harness.Session.CurrentStepKey.ShouldBe("detail");
        harness.Session.Answers.Single().SelectedOptionValue.ShouldBe("billing");
        result.Replies.ShouldContain(reply => reply.Text == "Account?");
    }

    [Fact]
    public async Task Handoff_and_intake_events_carry_the_chat_session()
    {
        var session = WaitingSession();
        var bus = Substitute.For<IDistributedEventBus>();
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(Guid.Parse("99999999-9999-9999-9999-999999999999"));
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 10, 30, 0, 0, 0, DateTimeKind.Utc));
        var publisher = new BotLifecyclePublisher(bus, guids, clock);

        await publisher.PublishIntakeCompletedAsync(session);
        await publisher.PublishHandoffAsync(session);

        await bus.Received().PublishAsync(
            Arg.Is<ChatBotIntakeCompletedEto>(eto => eto.ChatSessionId == session.ChatSessionId && eto.SessionStateId == session.Id),
            Arg.Any<bool>(),
            Arg.Any<bool>());
        await bus.Received().PublishAsync(
            Arg.Is<ChatBotHandoffEto>(eto => eto.ChatSessionId == session.ChatSessionId && eto.BotDefinitionId == session.BotDefinitionId),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    [Fact]
    public void Chat_bot_projects_do_not_reference_the_telegram_bot_connector()
    {
        var src = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src"));
        var projects = Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories);
        projects.Length.ShouldBeGreaterThan(0);
        foreach (var project in projects)
        {
            File.ReadAllText(project).ShouldNotContain("Channels.TelegramBot");
        }
    }

    private static BotSessionState WaitingSession()
    {
        var session = new BotSessionState(
            Guid.NewGuid(),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.NewGuid(),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.NewGuid(),
            1,
            BotChannelType.Telegram);
        session.BindOwner("visitor-a", null);
        session.EnterAwaiting(Guid.NewGuid(), "topic", DateTime.UtcNow);
        return session;
    }

    private static IAbpLazyServiceProvider Lazy(bool aiReplies, IChatBotAiCompletionSource source, bool localizer)
    {
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(ChatBotFeatures.AiReplies).Returns(aiReplies);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
        lazy.LazyGetService<IChatBotAiCompletionSource>().Returns(source);
        if (localizer)
        {
            var factory = Substitute.For<IStringLocalizerFactory>();
            var strings = Substitute.For<IStringLocalizer>();
            strings[Arg.Any<string>()].Returns(new LocalizedString("Ai:Fallback", "fallback-text"));
            factory.Create(typeof(ChatBotResource)).Returns(strings);
            lazy.LazyGetRequiredService<IStringLocalizerFactory>().Returns(factory);
        }

        return lazy;
    }

    private sealed class ChannelHarness
    {
        public const string Secret = "hook-secret";

        private ChannelHarness(
            BotConversationOrchestrator orchestrator,
            BotChannelBinding binding,
            BotSessionState session,
            IChatBotChannelBridge chat,
            Guid tenantId)
        {
            Orchestrator = orchestrator;
            Binding = binding;
            Session = session;
            Chat = chat;
            TenantId = tenantId;
        }

        public BotConversationOrchestrator Orchestrator { get; }

        public BotChannelBinding Binding { get; }

        public BotSessionState Session { get; }

        public IChatBotChannelBridge Chat { get; }

        public Guid TenantId { get; }

        public static ChannelHarness Create()
        {
            var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var botId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var session = WaitingSession();
            var binding = new BotChannelBinding(Guid.NewGuid(), tenantId, botId, BotChannelType.Telegram, BotPresentation.Chat, "tg");
            binding.SetEncryptedSecretsBlob(Secret);

            var bindings = Substitute.For<IBotChannelBindingRepository>();
            bindings.FindAsync(binding.Id, true, Arg.Any<CancellationToken>()).Returns(binding);
            bindings.GetListAsync(false, Arg.Any<CancellationToken>()).Returns(new List<BotChannelBinding> { binding });
            bindings.GetListAsync(
                    Arg.Any<System.Linq.Expressions.Expression<Func<BotChannelBinding, bool>>>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(new List<BotChannelBinding> { binding });

            var definition = new BotDefinition(botId, tenantId, "Help", "help");
            definition.Enable();
            definition.SetCompletionMessage("Done");
            var definitions = Substitute.For<IBotDefinitionRepository>();
            definitions.GetAsync(botId, true, Arg.Any<CancellationToken>()).Returns(definition);

            var flow = new BotIntakeFlow(session.FlowId, tenantId, botId, 1);
            var choice = new BotIntakeStep(Guid.NewGuid(), "topic", BotIntakeStepType.SingleChoice, BotPresentation.Chat, "What do you need?", 0, false);
            choice.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 0, "billing", "Billing", "detail"));
            flow.AddStep(choice);
            flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "detail", BotIntakeStepType.Text, BotPresentation.Chat, "Account?", 1));
            var flows = Substitute.For<IBotIntakeFlowRepository>();
            flows.GetAsync(flow.Id, true, Arg.Any<CancellationToken>()).Returns(flow);

            var sessions = Substitute.For<IBotSessionStateRepository>();
            sessions.GetAsync(session.Id, true, Arg.Any<CancellationToken>()).Returns(session);
            sessions.FindByChatSessionIdAsync(session.ChatSessionId, Arg.Any<CancellationToken>()).Returns(session);

            var chat = Substitute.For<IChatBotChannelBridge>();
            chat.FindSessionIdByExternalThreadAsync(BotConnectorNames.Telegram, Arg.Any<string>()).Returns(session.ChatSessionId);
            chat.PostQuestionCardAsync(Arg.Any<PostQuestionCardInput>()).Returns(Guid.NewGuid());

            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(ChatBotFeatures.Enable).Returns(true);
            var encryption = Substitute.For<IStringEncryptionService>();
            encryption.Decrypt(Secret).Returns(Secret);
            var dataFilter = Substitute.For<IDataFilter>();
            dataFilter.Disable<IMultiTenant>().Returns(Substitute.For<IDisposable>());
            var tenant = Substitute.For<ICurrentTenant>();
            tenant.Change(Arg.Any<Guid?>(), Arg.Any<string?>()).Returns(Substitute.For<IDisposable>());
            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.Id.Returns((Guid?)null);
            currentUser.IsAuthenticated.Returns(false);
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);

            var orchestrator = new BotConversationOrchestrator(
                Substitute.For<IBotChannelResolver>(),
                definitions,
                flows,
                sessions,
                Substitute.For<IChatIntegrationService>(),
                chat,
                Array.Empty<IFormQuestionCatalogReader>(),
                Substitute.For<IChatBotAiReplyService>());
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
            lazy.LazyGetRequiredService<IBotChannelBindingRepository>().Returns(bindings);
            lazy.LazyGetRequiredService<IStringEncryptionService>().Returns(encryption);
            lazy.LazyGetRequiredService<IDataFilter>().Returns(dataFilter);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(currentUser);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            orchestrator.LazyServiceProvider = lazy;
            return new ChannelHarness(orchestrator, binding, session, chat, tenantId);
        }
    }

    private sealed class IdentityEncryption : IStringEncryptionService
    {
        public string? Encrypt(string? plainText, string? passPhrase = null, byte[]? salt = null)
        {
            return plainText == null ? null : "enc:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(plainText));
        }

        public string? Decrypt(string? cipherText, string? passPhrase = null, byte[]? salt = null)
        {
            if (cipherText == null || !cipherText.StartsWith("enc:", StringComparison.Ordinal))
            {
                return cipherText;
            }

            return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cipherText["enc:".Length..]));
        }
    }
}
