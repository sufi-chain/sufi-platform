using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinitionDeleteWebhookTests
{
    private readonly IBotDefinitionRepository _definitions = Substitute.For<IBotDefinitionRepository>();
    private readonly IBotIntakeFlowRepository _flows = Substitute.For<IBotIntakeFlowRepository>();
    private readonly IBotChannelBindingRepository _bindings = Substitute.For<IBotChannelBindingRepository>();
    private readonly IdentityEncryption _encryption = new();
    private readonly ITelegramWebhookSetupService _webhook = Substitute.For<ITelegramWebhookSetupService>();

    [Fact]
    public async Task Delete_removes_telegram_webhooks_before_the_bindings()
    {
        var botId = Guid.NewGuid();
        var binding = StoredTelegramBinding(botId);
        _flows.GetListByBotAsync(botId).Returns(new List<BotIntakeFlow>());
        _bindings.GetListAsync(Arg.Any<System.Linq.Expressions.Expression<Func<BotChannelBinding, bool>>>())
            .Returns(new List<BotChannelBinding> { binding });

        await CreateService().DeleteAsync(botId);

        await _webhook.Received(1).DeleteWebhookAsync("123:token", Arg.Any<CancellationToken>());
        await _bindings.Received(1).DeleteManyAsync(
            Arg.Is<IEnumerable<BotChannelBinding>>(items => items.Single().Id == binding.Id),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await _definitions.Received(1).DeleteAsync(botId);
    }

    [Fact]
    public async Task Delete_still_removes_the_bot_when_deleteWebhook_fails()
    {
        var botId = Guid.NewGuid();
        var binding = StoredTelegramBinding(botId);
        _flows.GetListByBotAsync(botId).Returns(new List<BotIntakeFlow>());
        _bindings.GetListAsync(Arg.Any<System.Linq.Expressions.Expression<Func<BotChannelBinding, bool>>>())
            .Returns(new List<BotChannelBinding> { binding });
        _webhook.DeleteWebhookAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new InvalidOperationException("telegram down"));

        await CreateService().DeleteAsync(botId);

        await _bindings.Received(1).DeleteManyAsync(
            Arg.Any<IEnumerable<BotChannelBinding>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await _definitions.Received(1).DeleteAsync(botId);
    }

    [Fact]
    public void Current_binding_lookup_filters_by_bot_definition()
    {
        var source = File.ReadAllText(Find("BotConversationOrchestrator.cs"));
        var start = source.IndexOf("CurrentBindingAsync(Guid botDefinitionId", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var body = source.Substring(start, 500);
        body.ShouldContain("binding.BotDefinitionId == botDefinitionId");
        body.ShouldNotContain(".GetListAsync();");
    }

    private BotChannelBinding StoredTelegramBinding(Guid botId)
    {
        var binding = new BotChannelBinding(
            Guid.NewGuid(),
            null,
            botId,
            BotChannelType.Telegram,
            BotPresentation.Chat,
            "qa-chat");
        binding.SetEncryptedSecretsBlob(BotChannelSecrets.Encrypt(_encryption, "hook", "123:token"));
        return binding;
    }

    private BotDefinitionAppService CreateService()
    {
        var manager = new BotDefinitionManager(_definitions);
        var service = new BotDefinitionAppService(_definitions, _flows, _bindings, manager, _encryption);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetService<IGuidGenerator>(Arg.Any<IGuidGenerator>()).Returns(SimpleGuidGenerator.Instance);
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(Substitute.For<ICurrentTenant>());
        lazy.LazyGetService<ITelegramWebhookSetupService>().Returns(_webhook);
        service.LazyServiceProvider = lazy;
        manager.LazyServiceProvider = lazy;
        return service;
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "modules", "com", "chat-bot")))
        {
            dir = dir.Parent;
        }

        dir.ShouldNotBeNull();
        var root = Path.Combine(dir!.FullName, "modules", "com", "chat-bot", "src");
        return Directory.EnumerateFiles(root, fileName, SearchOption.AllDirectories).Single();
    }

    private sealed class IdentityEncryption : IStringEncryptionService
    {
        public string? Encrypt(string? plainText, string? passPhrase = null, byte[]? salt = null) => plainText;

        public string? Decrypt(string? cipherText, string? passPhrase = null, byte[]? salt = null) => cipherText;
    }
}
